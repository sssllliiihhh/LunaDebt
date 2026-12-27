#if UNITY_5_3_OR_NEWER
using System;
using System.Text;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace Luna
{
    public partial class Club : MonoBehaviour
    {
        Orbit game = new Orbit();
        Wire wire;
        int seat = -1, watch = -1, stake = 20;
        bool joining, menu = true, playing, atTable;
        string host = "", code = "", notice = "";
        float yaw, pitch = 5, sendIn, joinTime;
        Vector2 pad, origin;
        int left = -1, right = -1;
        Vector3 eye;
        Camera cam;
        Material velvet, lettering;
        Font signFont;

        void RefreshAtlas(Font font)
        {
            if (font == signFont && lettering != null)
                lettering.mainTexture = font.material.mainTexture;
        }
        readonly Transform[] actors = new Transform[6], arms = new Transform[6], boots = new Transform[12];
        readonly int[] seen = new int[6];
        readonly float[] walk = new float[6];
        readonly string[] calls =
        {
            "ЛИС",
            "ИСКРА",
            "НОВА",
            "ЗЕФИР",
            "КОМЕТА",
            "ПИК"
        };
        readonly int[] colors =
        {
            Hall.Rose,
            Hall.Mint,
            Hall.Gold,
            0xab83ff,
            0x6abaff,
            0xff8246
        };
        Guest Me => seat < 0 ? null : game.team[seat];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            new GameObject("Luna").AddComponent<Club>();
        }

        static Vector3 To(V v) => new Vector3(v.X, v.Y, v.Z);
        static Color32 Tone(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        Transform MeshObject(string label, Hall h, Transform parent = null)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(parent, false);
            var mesh = new Mesh();
            int n = h.faces.Count * 3;
            if (n > 65535)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            var pts = new Vector3[n];
            var tint = new Color32[n];
            var idx = new int[n];
            int j = 0;
            foreach (var f in h.faces)
            {
                pts[j] = To(f.a);
                pts[j + 1] = To(f.b);
                pts[j + 2] = To(f.c);
                for (int i = 0; i < 3; i++, j++)
                {
                    idx[j] = j;
                    tint[j] = Tone(f.rgb);
                }
            }

            mesh.vertices = pts;
            mesh.colors32 = tint;
            mesh.triangles = idx;
            mesh.RecalculateBounds();
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = velvet;
            return obj.transform;
        }

        void BuildGuest(int id)
        {
            int color = colors[id];
            var h = new Hall();
            h.Ring(V.UnitY * .05f, .38f, 0, 0, Hall.Ink, 16);
            h.Ring(V.UnitY * .49f, .26f, 0, .6f, color, 12);
            h.Ring(V.UnitY * .71f, .275f, 0, .09f, Hall.Dark, 12);
            h.Ring(V.UnitY * 1.09f, .31f, 0, .08f, Hall.Gold, 16);
            h.Box(Hall.P(0, 1.45f, 0), .74f, .57f, .62f, color);
            h.Box(Hall.P(0, 1.445f, .32f), .67f, .405f, .08f, Hall.Ink);
            for (int k = -1; k <= 1; k += 2)
            {
                h.Box(Hall.P(k * .145f, 1.505f, .37f), .062f, .135f, .025f, Hall.Ice);
                h.Box(Hall.P(k * .27f, 1.687f, 0), .13f, .143f, .17f, Hall.Gold);
                h.Box(Hall.P(k * .39f, 1.46f, 0), .075f, .28f, .27f, Hall.Dark);
            }

            h.Box(Hall.P(-.345f, .87f, 0), .14f, .45f, .19f, color);
            h.Box(Hall.P(-.345f, .62f, 0), .17f, .16f, .21f, Hall.Gold);
            actors[id] = MeshObject(calls[id], h);
            BuildMouth(id);
            BuildWardrobe(id);
            var arm = new Hall();
            arm.Box(Hall.P(0, -.22f, 0), .15f, .44f, .19f, color);
            arm.Box(Hall.P(0, -.48f, 0), .17f, .16f, .21f, Hall.Gold);
            arms[id] = MeshObject("Wave", arm, actors[id]);
            arms[id].localPosition = new Vector3(.35f, 1.1f, 0);
            for (int i = 0; i < 2; i++)
            {
                var foot = new Hall();
                foot.Box(Hall.P(0, -.24f, 0), .17f, .48f, .2f, Hall.Dark);
                foot.Box(Hall.P(0, -.43f, .045f), .2f, .16f, .3f, color);
                boots[id * 2 + i] = MeshObject("Boot", foot, actors[id]);
                boots[id * 2 + i].localPosition = new Vector3(i * .27f - .135f, .53f, 0);
            }

            actors[id].gameObject.SetActive(false);
        }

        void Start()
        {
            Application.runInBackground=true;
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            host = PlayerPrefs.GetString("host", host);
            if(host=="127.0.0.1")host="";
            if (Camera.main != null)
                Camera.main.gameObject.SetActive(false);
            cam = new GameObject("Eye").AddComponent<Camera>();
            cam.gameObject.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Tone(0x100d2a);
            cam.nearClipPlane = .105f;
            cam.farClipPlane = 50;
            cam.fieldOfView = 65;
            velvet = new Material(Resources.Load<Shader>("Velvet"));
            var h = new Hall();
            h.Construct(false);
            for(int t=0;t<tableRoots.Length;t++)
            {
                var station=new Hall();
                station.Station(t);
                tableRoots[t]=MeshObject("Station "+t,station);
            }
            MeshObject("Grand Royale", h);
            signFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            lettering = new Material(Resources.Load<Shader>("SignLettering"));
            RefreshAtlas(signFont);
            Font.textureRebuilt += RefreshAtlas;
            TextMesh Sign(string text,float x,float z,float angle,float y=5.39f)
            {
                var sign=new GameObject(text).AddComponent<TextMesh>();
                sign.transform.SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,angle,0));
                sign.font=signFont;
                sign.GetComponent<MeshRenderer>().sharedMaterial=lettering;
                sign.alignment=TextAlignment.Center;
                sign.anchor=TextAnchor.MiddleCenter;
                sign.fontSize=84;
                sign.characterSize=.071f;
                sign.color=Tone(0xffd891);
                sign.text=text;
                return sign;
            }
            for(int i=0;i<9;i++)
            {
                if(i==1)continue;
                float x=(i%3-1)*14,z=(i/3-1)*15;
                zoneSigns[i,0]=Sign(Floor.Rooms[i],x,z-.134f,0,3.88f);
                zoneSigns[i,1]=Sign(Floor.Rooms[i],x,z+.134f,180,3.88f);
            }
            Sign("Л И Ф Т",0,-19.6f,180,3.62f);
            BuildRegister();
            BuildCrowd();
            marquee.GetComponent<MeshRenderer>().sharedMaterial=lettering;
            for (int i = 0; i < 6; i++)
                BuildGuest(i);
            SetupShow();
            BuildArcade();
            BuildPads();
            BuildHands();
            BuildJourney();
            BuildSpecials();
            GroupStations();
            SetupAudio();
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE)
            RunCaptureIfRequested();
#endif
            LobbyCamera();
        }

        void LobbyCamera()
        {
            cam.transform.position = new Vector3(0, 1.63f, -8.3f);
            cam.transform.rotation = Quaternion.Euler(-6, Mathf.Sin(Time.time * .21f) * 6, 0);
        }

        LocalHost local;
        string address="";
        bool creating;

        static string LanAddress()
        {
            // Prefer a physical LAN over a VPN that handles the default route.
            string best="";
            int score=0;
            try
            {
                foreach(var nic in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if(nic.OperationalStatus!=System.Net.NetworkInformation.OperationalStatus.Up)continue;
                    string name=(nic.Name+" "+nic.Description).ToLowerInvariant();
                    var info=nic.GetIPProperties();
                    foreach(var item in info.UnicastAddresses)
                    {
                        var ip=item.Address;
                        if(ip.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork || System.Net.IPAddress.IsLoopback(ip))continue;
                        var bytes=ip.GetAddressBytes();
                        int rank=bytes[0]==192 && bytes[1]==168 ? 6 : bytes[0]==10 ? 5 : bytes[0]==172 && bytes[1]>=16 && bytes[1]<=31 ? 4 : 0;
                        if(rank==0)continue;
                        if(name.Contains("vpn") || name.Contains("tun") || name.Contains("xray") || name.Contains("default switch"))rank-=10;
                        if(name.Contains("wlan") || nic.NetworkInterfaceType==System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211)rank+=5;
                        try
                        {
                            foreach(var gateway in info.GatewayAddresses)
                                if(gateway.Address.AddressFamily==ip.AddressFamily && !gateway.Address.Equals(System.Net.IPAddress.Any)){rank+=6;break;}
                        }
                        catch(NotImplementedException) {}
                        if(rank>score){best=ip.ToString();score=rank;}
                    }
                }
            }
            catch(Exception ex){Debug.LogWarning("LAN interfaces: "+ex.Message);}
            if(best!="")return best;
            // Ask the routing table for the outgoing IPv4 interface. No datagram is sent.
            try
            {
                using(var route=new System.Net.Sockets.UdpClient(System.Net.Sockets.AddressFamily.InterNetwork))
                {
                    route.Connect(System.Net.IPAddress.Parse("192.0.2.1"),9);
                    return ((System.Net.IPEndPoint)route.Client.LocalEndPoint).Address.ToString();
                }
            }
            catch(Exception) { return ""; }
        }

        void Connect(bool create,bool dedicated=false)
        {
            if(joining || wire!=null)return;
            bool here=create && !dedicated;
            string endpoint=here?"127.0.0.1":host.Trim();
            if(endpoint.Length==0){notice="Введите IP ведущего";return;}
            if(!create && (code.Length!=6 || !int.TryParse(code,out int key) || key<100000))
            {
                notice="Введите шесть цифр кода комнаты";
                return;
            }
            notice="";
            creating=create;
            joining=true;
            joinTime=Time.realtimeSinceStartup;
            try
            {
                if(here)
                {
                    try { local=new LocalHost(); }
                    catch(System.Net.Sockets.SocketException ex) when(ex.SocketErrorCode==System.Net.Sockets.SocketError.AddressAlreadyInUse)
                    {
                        // An existing dedicated server can also create the room.
                    }
                }
                else PlayerPrefs.SetString("host",endpoint);
                address=endpoint=="127.0.0.1"?LanAddress():endpoint;
                wire=new Wire(endpoint,create?"":code.Trim());
            }
            catch(Exception ex)
            {
                Debug.LogWarning(ex.Message);
                Exit("Не удалось открыть соединение TCP 39714");
            }
        }

        void Disconnect()
        {
            wire?.Dispose();
            wire=null;
            local?.Dispose();
            local=null;
        }

        void Exit(string reason = "")
        {
            SetControls(-1, false);
            Mute();
            CloseShop();
            Disconnect();
            ResetSpeech();
            seat = watch = -1;
            game = new Orbit();
            if(reason=="" || creating)code="";
            menu = true;
            joining = playing = atTable = false;
            notice = reason;
            foreach (var a in actors)
                a.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if(fittingCamera!=null)Destroy(fittingCamera.gameObject);
            if(fittingModel!=null)Destroy(fittingModel.gameObject);
            if(fittingImage!=null)Destroy(fittingImage);
            if(mirrorMaterial!=null)Destroy(mirrorMaterial);
            Font.textureRebuilt -= RefreshAtlas;
            if (lettering != null) Destroy(lettering);
            Mute();
            Disconnect();
        }

        void Network()
        {
            if (wire == null)
                return;
            byte[] newest=null;
            while (wire.incoming.TryDequeue(out var packet))
            {
                if(packet[0]==Wire.JoinRejected && packet.Length==3)
                {
                    var refusal=(Wire.Refusal)packet[1];
                    Exit(refusal==Wire.Refusal.WrongVersion?"Версии игры различаются. Обновите игру у всех":
                        refusal==Wire.Refusal.RoomFull?"Комната заполнена":
                        refusal==Wire.Refusal.AlreadyHosting?"Ведущий уже создал комнату":"Комната с таким кодом не найдена");
                    return;
                }
                if (packet[0] == 1 && packet.Length==8)
                {
                    seat = packet[1] - 48;
                    code = Encoding.ASCII.GetString(packet, 2, 6);
                }

                if (packet[0] == 6)newest=packet;

                if (packet[0] >= 10 && packet[0] < 16)
                    ReceiveVoice(packet);
            }

            if (wire.closed || local?.error!=null || (joining && Time.realtimeSinceStartup - joinTime > 9))
            {
                Debug.LogWarning("LAN: "+(local?.error??wire.error));
                Exit(!joining?"Связь с ведущим потеряна":creating?"Сервер недоступен. Проверьте порт 39714":
                    wire.connected?"Проверьте код комнаты и версию игры":"Проверьте IP ведущего и общую сеть Wi-Fi");
                return;
            }

            if(newest==null || seat<0)return;
            if(newest.Length<2 || newest[1]!=Wire.Protocol)
            {
                Exit("Версии игры различаются. Обновите игру у всех");
                return;
            }
            try
            {
                game=Orbit.Read(Wire.Body(newest));
                joining=menu=false;
            }
            catch(System.IO.IOException)
            {
                Exit("Не удалось прочитать состояние комнаты. Проверьте версию игры");
            }
            catch(System.IO.InvalidDataException)
            {
                Exit("Состояние комнаты повреждено");
            }
        }

        void Begin()
        {
            if (wire == null)
                game.Start(seat, true);
            else
                wire.Send(4, Array.Empty<byte>());
        }

        void Act(int action)
        {
            if (wire == null)
                game.Action(seat, action, stake);
            else
                wire.Action(action,stake);
        }

        void ActAt(int table,int action)
        {
            if(wire==null)game.Action(seat,action,stake,expectedTable:table);
            else wire.TableAction(table,action,stake);
        }

        void Interact()
        {
            if(game.AtShop(Me))
            {
                if(shopOpen){shopOpen=false;return;}
                int piece=LookAtClothing();
                if(piece>=0)TryClothing(piece);
                else if(game.AtShopCounter(Me))shopOpen=true;
                return;
            }
            if(Inside && !atTable && InReach){Act(81);return;}
            int resident=game.NearResident(Me);
            if(resident>=0)Act(95+resident);
            else if(game.AtCar(Me))Act(Me.seated?85:80);
            else if(Inside && game.Available(Orbit.Near(Me.x,Me.z,game.level)))atTable=!atTable;
        }

        void Touches()
        {
            pad = Vector2.zero;
            bool hasLeft = false, hasRight = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    continue;
                if (t.phase == TouchPhase.Began)
                {
                    if (t.position.x < Screen.width * .4f && t.position.y < Screen.height * .54f && left < 0)
                    {
                        left = t.fingerId;
                        origin = t.position;
                    }
                    else if (t.position.x > Screen.width * .4f && right < 0 && !(t.position.x>Screen.width*.79f && t.position.y<Screen.height*.48f))
                    {
                        right = t.fingerId;
                    }
                }

                if (t.fingerId == left)
                {
                    hasLeft = true;
                    pad = Vector2.ClampMagnitude((t.position - origin) / (Screen.height * .115f), 1);
                }

                if (t.fingerId == right)
                {
                    hasRight = true;
                    Turn(t.deltaPosition * 125 / Screen.height);
                }
            }

            if (!hasLeft)
                left = -1;
            if (!hasRight)
                right = -1;
            if (Input.touchCount == 0)
            {
                pad = Vector2.ClampMagnitude(new Vector2((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0), (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0)), 1);
                if (Input.GetMouseButton(1))
                    Turn(new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3);
            }
        }

        void Turn(Vector2 delta)
        {
            yaw = (yaw + delta.x) % 360;
            pitch = Mathf.Clamp(pitch - delta.y, -58, 72);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9))
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.persistentDataPath, "Luna-" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png"));
            Network();
            SyncWardrobe();
            hands.gameObject.SetActive(!menu && game.phase==1);
            AnimateSpeech();
            if(game.phase!=4 && roof!=null && roof.gameObject.activeSelf)
            {
                roof.gameObject.SetActive(false);
                foreach(var a in actors)a.gameObject.SetActive(false);
                finaleTime=0;
                lastBeat=0;
            }
            UpdateTower();
            AnimateShow();
            if (menu)
            {
                cam.fieldOfView = 65;
                LobbyCamera();
                return;
            }

            if (wire == null)
                game.Tick(Time.deltaTime);
            if (Me == null)
                return;
            if (game.phase != 1)
            {
                playing = false;
                SetControls(-1, false);
                cam.fieldOfView = 65;
                Mute();
                if(game.phase==4)ShowEnding();
                else LobbyCamera();
                if (wire != null && (sendIn -= Time.deltaTime) < 0)
                {
                    sendIn = 2;
                    wire.Input(0, 0, 0);
                }

                return;
            }

            if(previousRoute!=game.route)
            {
                playing=false;previousRoute=game.route;journeyClock=0;
                fast=sprintButton=false;
            }
            if(game.Transit){TravelView();return;}
            if (!playing)
            {
                playing = true;
                stake=Mathf.Max(20*game.Scale,game.MinBet(0));
                ClearDraft(-1);
                promptUntil=0;
                mapOpen=false;mapTarget=-1;CloseShop();
                confirmEnd=0;
                watch = -1;
                atTable = false;
                pitch = 5;
                yaw = Me.yaw;
                sendIn = 0;
                eye = District+new Vector3(Me.x, 1.65f, Me.z);
                cam.transform.rotation=Quaternion.Euler(pitch,yaw,0);
                Array.Clear(seen, 0, 6);
            }

            if (watch >= 0 && game.team[watch] == null)
                watch = -1;
            pad = Vector2.zero;
            if(shopOpen && (!game.AtShopCounter(Me) || Input.GetKeyDown(KeyCode.Escape)))shopOpen=false;
            if (!atTable && watch < 0 && !mapOpen && !shopOpen)
                Touches();
            else
                left = right = -1;
            Vector3 move = Quaternion.Euler(0, yaw, 0) * new Vector3(pad.x, 0, pad.y);
            if (wire == null)
                game.Move(Me, move.x, move.z, yaw, Time.deltaTime);
            else if ((sendIn -= Time.deltaTime) <= 0)
            {
                sendIn = .047f;
                wire.Input(move.x, move.z, yaw);
            }

            bool run=!atTable && watch<0 && !mapOpen && (sprintButton || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            if(run!=fast){fast=run;Act(run?93:94);}
            if(!atTable && watch<0 && !mapOpen && !shopOpen && Input.GetKeyDown(KeyCode.Space))Act(91);
            if(Inside && !atTable && watch<0 && Input.GetKeyDown(KeyCode.M))mapOpen=!mapOpen;
            if(mapOpen && Input.GetKeyDown(KeyCode.Escape))mapOpen=false;
            if(Input.GetKeyDown(KeyCode.E) && watch<0 && !mapOpen)Interact();
            var focus = watch < 0 ? Me : game.team[watch];
            float blend = 1 - Mathf.Exp(-19 * Time.deltaTime);
            int near = Inside?Orbit.Near(focus.x, focus.z,game.level):-1;
            if(!game.Available(near))near=-1;
            if (atTable && near < 0)
                atTable = false;
            bool close = (atTable || watch >= 0) && near >= 0;
            Vector3 destination = District+new Vector3(focus.x, 1.65f+focus.height, focus.z);
            Quaternion rot = Quaternion.Euler(pitch, watch < 0 ? yaw : focus.yaw, 0);
            float fov = focus.sprinting && pad.magnitude>.2f?80:74;
            if (close)
            {
                var target = Centre(near);
                int kind=Orbit.Kind(near);
                if (kind == 2)
                {
                    target += new Vector3(0, .46f, -.80f);
                    destination = target + new Vector3(0, .055f, -1.69f);
                    fov = 53;
                }
                else if(kind==0)
                {
                    target+=new Vector3(0,.14f,-.63f);
                    destination=target+new Vector3(0,3.68f,-2.68f);
                    fov=54;
                }
                else if(kind==5)
                {
                    target+=new Vector3(0,.90f,-.06f);
                    destination=target+new Vector3(0,.08f,-3.95f);
                    fov=56;
                }
                else if(kind==6)
                {
                    target.z-=.14f;
                    destination=target+new Vector3(0,2.96f,-3.1f);
                    fov=50;
                }
                else if(kind>=Orbit.Plinko)
                {
                    target.y=1.99f;
                    destination=target+new Vector3(0,0,-3.87f);
                    fov=54;
                }
                else if(kind>=7)
                {
                    target.y+=.08f;
                    destination=target+new Vector3(0,2.35f,-2.03f);
                    fov=50;
                }
                else if (kind == 4)
                {
                    target.y=1.36f;
                    target.z-=.24f;
                    destination=target+new Vector3(0,.81f,-2.18f);
                    fov=43;
                }
                else
                {
                    destination = target + (kind == 1 ? new Vector3(0, 2.28f, -2.08f) : new Vector3(0, 1.96f, -1.32f));
                    target.z -= .1f;
                    if (kind == 3)
                        target.y += .23f;
                    fov = 51;
                }

                rot = Quaternion.LookRotation(target - destination);
            }

            float glide = 1 - Mathf.Exp(-9 * Time.deltaTime);
            eye = Vector3.Lerp(eye, destination, close ? glide : blend);
            cam.transform.position = eye;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, glide);
            if(focus.tonicBuff>0 && !close)rot*=Quaternion.Euler(.35f*Mathf.Sin(Time.time*2),0,.8f*Mathf.Cos(Time.time*2));
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, rot, close ? glide : blend);
            SetControls(near, close && watch < 0);
            UpdatePads(near,close && watch<0);
            AnimateHands(close,move.magnitude*(fast?1.45f:1));
            if(Inside)UpdateCrowd(close,near);
            for (int i = 0; i < 6; i++)
            {
                var g = game.team[i];
                var a = actors[i];
                bool visible = g != null && !g.seated && i != seat && i != watch && (!close || Orbit.Dist(g.x, g.z, near) > 3.3f);
                if (a.gameObject.activeSelf != visible)
                    a.gameObject.SetActive(visible);
                if (g == null)
                    continue;
                if (seen[i] != g.serial)
                {
                    seen[i] = g.serial;
                    if (g.serial > 0 && g.wait > 0)
                    {
                        if (g.table == 4)
                            Feedback(g, i);
                    }
                }

                if (!visible)
                    continue;
                DressGuest(i,g);
                Vector3 target = District+new Vector3(g.x,g.height,g.z);
                if((target-a.position).sqrMagnitude>64)a.position=target;
                float speed = Mathf.Clamp01((target - a.position).magnitude * 6);
                walk[i] += Time.deltaTime * speed * 11;
                float step = Mathf.Sin(walk[i]) * speed;
                bool emote = g.gesture > 0;
                float beat = Mathf.Sin(Time.time * 12);
                target.y += Mathf.Abs(step) * .06f;
                a.position = Vector3.Lerp(a.position, target, blend);
                a.rotation = Quaternion.Slerp(a.rotation, Quaternion.Euler(0, g.yaw + (emote && g.pose == 2 ? g.gesture * 360 : 0), 0), blend);
                arms[i].localRotation = Quaternion.Euler(step * 28, 0, emote ? 140 + beat * 35 : 8);
                for (int k = 0; k < 2; k++)
                    boots[i * 2 + k].localRotation = Quaternion.Euler(step * (k == 0 ? 31 : -31), 0, 0);
            }

            VoiceUpdate();
        }
    }
}
#endif
