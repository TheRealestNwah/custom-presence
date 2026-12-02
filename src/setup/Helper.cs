// The browser helper (native-messaging host). The browser starts it when the extension loads; it
// reads playback lists from stdin and serves the latest one to the BetterDiscord plugin at
// GET http://127.0.0.1:47823/playback. stdout belongs to native messaging, so logging goes to stderr.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace CustomPresence
{
    static class Helper
    {
        const int DefaultPort = 47823;
        const int MaxMessageBytes = 8 * 1024 * 1024;
        static readonly Regex LocalHost = new Regex(@"^(127\.0\.0\.1|localhost)(:\d+)?$", RegexOptions.IgnoreCase);

        static volatile string snapshot = Snapshot(new object[0]);

        static void Log(string message)
        {
            try { Console.Error.WriteLine("[custom-presence-helper] " + message); } catch { }
        }

        static JavaScriptSerializer Json()
        {
            JavaScriptSerializer s = new JavaScriptSerializer();
            s.MaxJsonLength = int.MaxValue;
            return s;
        }

        static string Snapshot(object items)
        {
            long now = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
            Dictionary<string, object> snap = new Dictionary<string, object>();
            snap["items"] = items;
            snap["updatedAt"] = now;
            return Json().Serialize(snap);
        }

        public static int Run()
        {
            int port = DefaultPort;
            int fromEnv;
            if (int.TryParse(Environment.GetEnvironmentVariable("CUSTOM_PRESENCE_PORT"), out fromEnv) && fromEnv > 0) port = fromEnv;

            Thread server = new Thread(delegate () { Serve(port); });
            server.IsBackground = true;
            server.Start();

            // The browser closes stdin when it quits or the extension unloads.
            ReadMessages(Console.OpenStandardInput());
            return 0;
        }

        /** Native messaging frames are a 4-byte little-endian length followed by UTF-8 JSON. */
        static void ReadMessages(Stream stdin)
        {
            byte[] header = new byte[4];
            while (ReadExactly(stdin, header, 4))
            {
                int length = BitConverter.ToInt32(header, 0);
                if (length < 0 || length > MaxMessageBytes) { Log("message too large; quitting"); return; }
                byte[] body = new byte[length];
                if (!ReadExactly(stdin, body, length)) return;
                try
                {
                    Dictionary<string, object> message = Json().DeserializeObject(Encoding.UTF8.GetString(body)) as Dictionary<string, object>;
                    object type, items;
                    if (message != null && message.TryGetValue("type", out type) && "playback".Equals(type)
                        && message.TryGetValue("items", out items) && items is IList)
                        snapshot = Snapshot(items);
                }
                catch (Exception e) { Log("bad message: " + e.Message); }
            }
        }

        static bool ReadExactly(Stream s, byte[] buf, int count)
        {
            int read = 0;
            while (read < count)
            {
                int n = s.Read(buf, read, count - read);
                if (n <= 0) return false;
                read += n;
            }
            return true;
        }

        static void Serve(int port)
        {
            TcpListener listener;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, port);
                listener.Start();
            }
            catch (SocketException)
            {
                Log("port " + port + " is already in use; is another helper running?");
                return;
            }
            Log("serving http://127.0.0.1:" + port + "/playback");
            while (true)
            {
                TcpClient client;
                try { client = listener.AcceptTcpClient(); }
                catch (Exception e) { Log("accept failed: " + e.Message); continue; }
                ThreadPool.QueueUserWorkItem(delegate { Answer(client); });
            }
        }

        static void Answer(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 3000;
                    client.SendTimeout = 3000;
                    NetworkStream stream = client.GetStream();
                    string request = ReadHead(stream);
                    if (request == null) return;
                    string[] lines = request.Split(new[] { "\r\n" }, StringSplitOptions.None);
                    string[] first = lines[0].Split(' ');
                    string host = "";
                    foreach (string line in lines)
                        if (line.StartsWith("Host:", StringComparison.OrdinalIgnoreCase)) host = line.Substring(5).Trim();

                    // Only answer requests addressed to localhost (guards against DNS rebinding from web pages).
                    if (!LocalHost.IsMatch(host)) Respond(stream, "403 Forbidden", null);
                    else if (first.Length >= 2 && first[0] == "GET" && first[1] == "/playback") Respond(stream, "200 OK", snapshot);
                    else Respond(stream, "404 Not Found", null);
                }
                catch (Exception) { }
            }
        }

        /** The request line and headers, up to the blank line. Null if it's too long or never ends. */
        static string ReadHead(NetworkStream stream)
        {
            MemoryStream buf = new MemoryStream();
            byte[] one = new byte[1];
            while (buf.Length < 16384)
            {
                if (stream.Read(one, 0, 1) <= 0) return null;
                buf.WriteByte(one[0]);
                long n = buf.Length;
                byte[] b = buf.GetBuffer();
                if (n >= 4 && b[n - 4] == '\r' && b[n - 3] == '\n' && b[n - 2] == '\r' && b[n - 1] == '\n')
                    return Encoding.ASCII.GetString(b, 0, (int)n - 4);
            }
            return null;
        }

        static void Respond(NetworkStream stream, string status, string json)
        {
            byte[] body = json == null ? new byte[0] : Encoding.UTF8.GetBytes(json);
            StringBuilder head = new StringBuilder();
            head.Append("HTTP/1.1 ").Append(status).Append("\r\n");
            if (json != null) head.Append("Content-Type: application/json\r\nCache-Control: no-store\r\n");
            head.Append("Content-Length: ").Append(body.Length).Append("\r\nConnection: close\r\n\r\n");
            byte[] h = Encoding.ASCII.GetBytes(head.ToString());
            stream.Write(h, 0, h.Length);
            stream.Write(body, 0, body.Length);
        }
    }
}
