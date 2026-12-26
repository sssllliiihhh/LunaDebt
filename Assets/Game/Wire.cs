using System;
using System.IO;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Threading;

namespace Luna
{
    public sealed class Wire : IDisposable
    {
        public const int Port = 39714;
        readonly TcpClient socket;
        readonly BlockingCollection<byte[]> outgoing = new BlockingCollection<byte[]>(64);
        public readonly ConcurrentQueue<byte[]> incoming = new ConcurrentQueue<byte[]>();
        public volatile bool closed, connected;
        public volatile string error = "";
        public Wire(TcpClient accepted)
        {
            socket = accepted;
            Run();
        }

        public Wire(string host, string code)
        {
            socket = new TcpClient();
            Background(() =>
            {
                socket.Connect(host, Port);
                Run();
                Send(1, System.Text.Encoding.ASCII.GetBytes(code));
            });
        }

        void Background(ThreadStart f)
        {
            new Thread(() =>
            {
                try
                {
                    f();
                }
                catch (Exception e)
                {
                    error = e.Message;
                }
                finally
                {
                    if (error != "")
                        Dispose();
                }
            })
            {
                IsBackground = true
            }.Start();
        }

        void Run()
        {
            connected=true;
            socket.NoDelay = true;
            socket.SendTimeout = 3500;
            socket.ReceiveTimeout = 15000;
            var stream = socket.GetStream();
            Background(() =>
            {
                var r = new BinaryReader(stream);
                while (!closed)
                {
                    int n = r.ReadUInt16();
                    if (n < 1 || n > 4096 || incoming.Count > 100)
                        throw new IOException("Packet");
                    var b = r.ReadBytes(n);
                    if (b.Length != n)
                        throw new EndOfStreamException();
                    incoming.Enqueue(b);
                }
            });
            Background(() =>
            {
                foreach (var b in outgoing.GetConsumingEnumerable())
                    stream.Write(b, 0, b.Length);
            });
        }

        public void Send(byte type, byte[] data)
        {
            if (closed)
                return;
            byte[] b = new byte[data.Length + 3];
            b[0] = (byte)(data.Length + 1);
            b[1] = (byte)((data.Length + 1) >> 8);
            b[2] = type;
            Buffer.BlockCopy(data, 0, b, 3, data.Length);
            try
            {
                if (!outgoing.TryAdd(b))
                    Dispose();
            }
            catch (InvalidOperationException)
            {
            }
        }

        public void Action(int choice,int amount)
        {
            var data=new byte[5];
            data[0]=(byte)choice;
            Buffer.BlockCopy(BitConverter.GetBytes(amount),0,data,1,4);
            Send(3,data);
        }

        public void Input(float x, float z, float yaw)
        {
            var b = new byte[12];
            Buffer.BlockCopy(new[] { x, z, yaw }, 0, b, 0, 12);
            Send(2, b);
        }

        public static byte[] Body(byte[] p)
        {
            var b = new byte[p.Length - 1];
            Buffer.BlockCopy(p, 1, b, 0, b.Length);
            return b;
        }

        public void Dispose()
        {
            closed = true;
            outgoing.CompleteAdding();
            socket.Close();
        }
    }
}
