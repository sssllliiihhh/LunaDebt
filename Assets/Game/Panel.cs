#if UNITY_5_3_OR_NEWER
using UnityEngine;
using Stop=Luna.Orbit.Stop;

namespace Luna
{
    public partial class Club
    {
        const int cream = 0xffecd5, muted = 0xbab1da, navy = 0x141126, tile = 0x342a50, teal = Hall.Mint, pink = Hall.Rose, gold = Hall.Gold;
        GUIStyle label, field;
        float width, scale;
        readonly string[] events =
        {
            "Обычная смена",
            "Прибыль +50%",
            "Возврат потерь 50%",
            "Время +10 с",
            "Премия +60"
        };
        void Fill(float x, float y, float w, float h, int color, float alpha = 1)
        {
            Color c = Tone(color);
            c.a = alpha;
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Text(float x, float y, float w, float h, string value, int size = 17, int col = cream, bool align = false)
        {
            label.fontSize = size;
            label.alignment = align ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            label.normal.textColor = Tone(col);
            GUI.Label(new Rect(x, y, w, h), value, label);
        }

        void Rounded(float x,float y,float w,float h,float radius,int color)
        {
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Tone(color),0,radius);
        }

        bool Btn(float x, float y, float w, string value, int col = tile, float h = 46)
        {
            Rect r = new Rect(x, y, w, h);
            Rounded(x,y+2,w,h,11,0x100d20);
            Rounded(x,y,w,h,11,r.Contains(Event.current.mousePosition)?Hall.Shade(col,.82f):col);
            Text(x, y, w, h, value, 16, col == teal || col == gold ? navy : cream);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void Panel(float x, float y, float w, float h, int accent = gold)
        {
            Fill(x, y, w, h, navy, .96f);
            Fill(x, y, w, 3, accent);
        }

        void OnGUI()
        {
            if (cam == null)
                return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Clip,
                    richText = false
                };
                field = new GUIStyle(GUI.skin.textField)
                {
                    fontSize = 21,
                    alignment = TextAnchor.MiddleCenter
                };
            }

            var safe = Screen.safeArea;
            scale = Mathf.Min(safe.height / 540, safe.width / 940);
            if (scale <= 0)
                return;
            width = safe.width / scale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, (Screen.height - safe.center.y) - 270 * scale, 0), Quaternion.identity, Vector3.one * scale);
            float mid = width / 2;
            if (menu)
            {
                Fill(0, 0, width, 540, navy, .21f);
                Panel(30, 32, 403, 475);
                Text(55, 48, 347, 27, "G R A N D    R O Y A L E", 14, gold, true);
                Text(52, 71, 364, 72, "LUNA DEBT", 53, cream, true);
                Text(56, 141, 340, 27, "Выполните норму до конца дня", 17, muted, true);
                if (joining)
                {
                    Text(53, 220, 350, 45, "Подключение…");
                    if (Btn(55, 292, 350, "ОТМЕНА"))
                        Exit();
                    return;
                }

                if (Btn(55, 184, 350, "ОДИНОЧНАЯ СМЕНА", teal))
                {
                    seat = game.Add();
                    menu = false;
                    Begin();
                    return;
                }

                if (Btn(55,240,350,"СОЗДАТЬ КОМНАТУ   /   2–6",gold))
                {
                    Connect(true);
                    return;
                }
                Text(55,290,350,26,"IP ВЕДУЩЕГО   /   ОБЩАЯ СЕТЬ WI-FI",13,muted,true);
                host=GUI.TextField(new Rect(55,319,350,39),host,90,field);
                GUI.SetNextControlName("roomCode");
                code=GUI.TextField(new Rect(55,365,140,44),code,6,field);
                if(code=="" && GUI.GetNameOfFocusedControl()!="roomCode")
                    Text(55,365,140,44,"КОД",13,muted);
                if(Btn(205,365,200,"ВОЙТИ ПО КОДУ",tile,44))Connect(false);
                if(Btn(55,414,350,"СОЗДАТЬ НА СЕРВЕРЕ ПО IP",tile,32))Connect(true,true);
                Text(46, 447, 370, 46, notice == "" ? "Только виртуальные фишки" : notice, 14, notice == "" ? muted : pink);
                return;
            }

            if (Me == null)
                return;
            if(game.phase==4){EndingOverlay(mid);return;}
            if (game.phase != 1)
            {
                if(game.phase==3)Fill(0,0,width,540,0x050309,1);
                Panel(mid - 250, 72, 500, 398);
                Text(mid - 240, 94, 480, 58, game.phase == 0 ? "КОД   " + code : game.phase == 2 ? (game.round==18?"БАШНЯ ПРОЙДЕНА":"КВОТА ВЫПОЛНЕНА") : "ИГРА ОКОНЧЕНА", 34, game.phase == 3 ? pink : teal);
                Text(mid - 235, 151, 470, 32, game.phase == 0 ? (address==""?"Узнайте IP в настройках Wi-Fi":"IP   "+address+"     •     "+game.Count+" / 6") : "День "+game.round+"   /   Квота "+game.quota+"   /   Банк "+game.Balance, 18);
                for (int i = 0; i < 6; i++)
                    if (game.team[i] != null)
                        Text(mid - 210 + i % 3 * 140, 204 + i / 3 * 44, 140, 44, calls[i] + (seat == i ? " •" : ""), 17, colors[i]);
                if(game.phase!=0)
                {
                    Fill(mid-201,185,402,9,tile);
                    Fill(mid-201,185,402*Mathf.Clamp01((float)game.Balance/Mathf.Max(1,game.quota)),9,game.phase==2?teal:pink);
                    Text(mid-220,284,440,32,"Итог дня   "+(game.Balance-game.opening).ToString("+0;-0;0")+"    •    Билеты "+game.tickets,17,gold);
                }
                if(game.phase==0)
                    Text(mid-235,282,470,32,local!=null?"Передайте друзьям IP и код. Не закрывайте игру.":"Одна сеть Wi-Fi   /   5 минут",14,muted);
                if (seat == game.Leader && (wire == null || game.Count >= 2))
                {
                    if (Btn(mid - 204, 320, 408, game.phase == 2 ? (game.round==18?"НОВАЯ ИГРА":"ДЕНЬ "+(game.round+1)+"   /   "+Orbit.Titles[game.round/3]) : game.phase==3?"ЗАНОВО   /   "+Mathf.Max(0,Mathf.CeilToInt(Orbit.EndingDuration+6-game.ending))+" с":"НАЧАТЬ", teal))
                        Begin();
                }
                else
                    Text(mid - 210, 320, 420, 46, game.Count < 2 ? "Ждём второго игрока" : "Ведущий начнёт смену");
                if (Btn(mid - 204, 382, 408, "В МЕНЮ"))
                    Exit();
                return;
            }

            if(game.Transit)
            {
                bool car=game.route==Stop.Outbound || game.route==Stop.Return;
                bool returning=game.route==Stop.Return;
                float u=Mathf.Clamp01(journeyClock/(car?Orbit.DriveTime:Orbit.LiftTime));
                string caption=game.route==Stop.Outbound?"В КАЗИНО":returning?(u<.48f?"ПРОВЕРКА КВОТЫ":game.bank>=game.quota?"КВОТА ВЫПОЛНЕНА":"КВОТА НЕ ВЫПОЛНЕНА"):
                    game.route==Stop.Descent?"СПУСК   /   1 ЭТАЖ":"ЭТАЖ "+game.destination+"   /   "+Orbit.Titles[game.destination-1];
                Panel(mid-225,402,450,102);
                Text(mid-221,409,442,38,caption,23,gold);
                string note=returning?"Банк "+game.bank+"   /   Квота "+game.quota:car?"День "+game.round+"   •   Grand Royale":game.route==Stop.Descent?"К лимузину":Orbit.Perks[game.destination-1];
                Text(mid-218,447,436,35,note,17);
                Fill(mid-213,490,426*u,5,teal);
                return;
            }
            if(emotesOpen){DrawEmotes(mid);return;}
            if (!atTable && watch < 0 && Inside && !mapOpen)Markers(mid);
            int sec = Mathf.Max(0, Mathf.CeilToInt(game.seconds));
            Panel(14, 12, 330, 66, teal);
            Text(20, 17, 148, 22, "ОБЩИЙ БАНК", 12, muted);
            Text(20, 37, 148, 38, game.bank.ToString(), 25, teal);
            Text(167, 17, 161, 22, "КВОТА", 12, muted);
            Text(167, 37, 161, 38, game.quota.ToString(), 25, gold);
            Panel(mid - 94, 12, 188, 66, sec < 40 ? pink : gold);
            Text(mid-92,14,184,37,Inside?(sec/60)+":"+(sec%60).ToString("00"):game.route==Stop.Home?"ДОМ":game.route==Stop.Pickup?"ВЫХОД":"ЛОББИ",24,Inside && sec<40?pink:cream);
            Text(mid - 94, 51, 188, 22, !Inside?(game.route==Stop.Home?"Подготовка":game.route==Stop.Pickup?"Конец дня":"Выбор этажа"):game.flux==4?"Премия +"+60*game.Scale:events[game.flux], 14, muted);
            Fill(mid - 94, 75, 188 * Mathf.Clamp01(game.shift / 30), 3, teal);
            Panel(width - 259, 12, 184, 56, gold);
            Text(width - 258, 16, 182, 25, "ДЕНЬ " + game.round + "   /   ЭТАЖ " + game.level, 14, gold);
            Text(width - 258, 39, 182, 25, "БИЛЕТЫ "+game.tickets+"   •   ЩИТ "+game.shields, 13, teal);
            if (Btn(width - 65, 15, 51, "×"))
            {
                Exit();
                return;
            }

            if (wire != null)
            {
                if (Btn(width - 185, 72, 171, miked ? "МИКР. ВКЛ" : pending ? "ДОСТУП…" : "МИКР. ВЫКЛ", miked ? teal : tile, 40))
                {
                    if (miked || pending)
                        Mute();
                    else
                        StartCoroutine(Unmute());
                }

                Text(width - 185, 114, 171, 25, "КОД  " + code, 15);
            }

            if(game.rewindNotice>0)Text(mid-158,105,316,34,"ОТМОТКА   +60 С   •   БАНК "+game.bank,16,teal);
            if(Inside && watch<0)
            {
                const int pageSize=3;
                float gy=143;
                int bagMask=Me.inventory|Me.perks|(game.shields>0?1:0);
                int pages=Mathf.Max(1,(Orbit.CountBits(bagMask)+pageSize-1)/pageSize);
                bagPage=Mathf.Clamp(bagPage,0,pages-1);
                if(pages>1 && Btn(width-173,113,159,"СУМКА  "+(bagPage+1)+"/"+pages,tile,28))bagPage=(bagPage+1)%pages;
                int seenItems=0;
                for(int item=0;item<Orbit.Goods.Length;item++)
                {
                    bool ready=Me.Packed(item);
                    if(!ready && !(item==0?game.shields>0:Me.Owns(item)))continue;
                    int row=seenItems++;
                    if(row<bagPage*pageSize || row>=(bagPage+1)*pageSize)continue;
                    bool wait=item==Orbit.Rewind && game.rewindWait>0;
                    float gx=width-173;
                    Rounded(gx,gy,159,43,9,ready&&!wait?0x62432c:navy);
                    GUI.DrawTexture(new Rect(gx+5,gy+4,35,35),Badge(item));
                    Text(gx+41,gy+1,115,20,Orbit.Goods[item],12,cream);
                    float remaining=item==Orbit.Beacon?Me.beaconBuff:item==Orbit.Tonic?Me.tonicBuff:item==Orbit.Concert?Me.concertBuff:0;
                    string state=wait?"Через "+game.rewindWait+" с":ready?"ПРИМЕНИТЬ":remaining>0?Mathf.CeilToInt(remaining)+" с":item==Orbit.Series?Me.wins+" / 3":"АКТИВНО";
                    Text(gx+41,gy+20,115,20,state,12,ready?gold:teal);
                    if(ready && !wait && GUI.Button(new Rect(gx,gy,159,43),"",GUIStyle.none))
                    {
                        Act(110+item);
                        return;
                    }
                    gy+=46;
                }
                if(atTable && Me.Owns(Orbit.Coin))Text(mid-150,80,300,22,"Фрибет до "+game.FreeLimit,15,gold);
            }
            if (game.bonus > 0 && game.collector >= 0)
                Text(mid - 220, 80, 440, 32, calls[game.collector] + "   •   ЖЕТОН   +"+game.TokenValue, 16, gold);
            if(shopOpen && game.AtShopCounter(Me))
            {
                if(Btn(mid+160,88,132,"ЗАКРЫТЬ",tile,38)){shopOpen=false;return;}
                DrawGoods(mid);
                return;
            }
            if (watch < 0 && !atTable)
            {
                if(Btn(width-154,286,137,fast?"БЕГ   •   ВКЛ":"СПРИНТ",fast?teal:tile,50))sprintButton=!sprintButton;
                if(Btn(width-154,348,137,"ПРЫЖОК",tile,55))Act(91);
                int t=Inside?Orbit.Near(Me.x,Me.z,game.level):-1;
                if(!game.Available(t))t=-1;
                if(Inside && Btn(width-364,85,171,"КАРТА   ◇",tile,39)) mapOpen=!mapOpen;
                if(mapOpen){DrawMap(mid);return;}
                if(t>=0 && !mapOpen && !InReach)
                {
                    var aim=FindPad(t,cam.ViewportPointToRay(new Vector3(.5f,.5f,0)));
                    if(aim!=null)Text(mid-105,284,210,30,"E   /   "+aim.obj.name,16,gold);
                    var ev=Event.current;
                    if(ev.type==EventType.MouseDown && ev.button==0 && ev.mousePosition.y>150 &&
                       ev.mousePosition.y<410 && ev.mousePosition.x>216 && ev.mousePosition.x<width-190)
                    {
                        var pos=GUI.matrix.MultiplyPoint3x4(ev.mousePosition);
                        var hit=FindPad(t,cam.ScreenPointToRay(new Vector3(pos.x,Screen.height-pos.y,0)));
                        if(hit!=null)
                        {
                            atTable=true;
                            ev.Use();
                            return;
                        }
                    }
                }
                if(game.AtLift(Me))DrawElevator(mid);
                else if(!Inside)
                {
                    string hint=game.route==Stop.Home?"Магазин слева от дома   •   Лимузин во дворе":game.route==Stop.Entrance?"Пройдите к лифту":"Сядьте в лимузин у выхода";
                    if(game.AtShop(Me))hint="Одежда слева   •   Снаряжение справа";
                    if(game.boarding>0)hint="Отправление через "+Mathf.CeilToInt(game.boarding)+" с   •   "+game.Boarded+" / "+game.Count;
                    else if(Me.seated)hint="В машине   •   Ждём команду";
                    int resident=game.NearResident(Me);
                    if(resident>=0 && !Me.seated)
                    {
                        var r=game.residents[resident];
                        if(r.plan==0)
                        {
                            hint=game.bank>=Orbit.Gift?"Из общего банка  •  Один раз за день":"В общем банке мало денег";
                            if(game.bank>=Orbit.Gift && Btn(mid-148,403,296,(Application.isMobilePlatform?"":"E   /   ")+"ДАТЬ "+Orbit.Gift+" МОНЕТ",teal,55))Act(95+resident);
                        }
                        else hint=r.plan==1?"Отправился в казино":r.time<10?"Пошёл в магазин":"Вернулся с бутылкой";
                    }
                    if(fittingPiece<0)
                    {
                        Rounded(mid-227,473,454,40,10,navy);
                        Text(mid-225,473,450,40,hint,16,gold);
                    }
                    if(game.AtShopCounter(Me) && fittingPiece<0 && Btn(mid-144,410,288,(Application.isMobilePlatform?"":"E   /   ")+"СНАРЯЖЕНИЕ",teal,45))
                        shopOpen=true;
                    DrawFittingControls(mid);
                    if(Me.seated && Btn(mid-165,409,330,"ВЫЙТИ ИЗ МАШИНЫ",tile,48))Act(85);
                    if(game.AtCar(Me) && !Me.seated && Btn(mid-182,403,364,game.route==Stop.Home?"СЕСТЬ   /   В КАЗИНО":"СЕСТЬ   /   ЗАВЕРШИТЬ ДЕНЬ",teal,55))Act(80);
                }
                else if (InReach)
                {
                    if (Btn(width - 258, 421, 230, (Application.isMobilePlatform?"":"E  /  ")+"ЗАБРАТЬ  +"+game.TokenValue, gold, 65))
                        Act(81);
                }
                else if (t >= 0)
                {
                    if (Btn(width - 258, 421, 230, Orbit.Names[Orbit.Kind(t)] + "   ›", teal, 65))
                        atTable = true;
                }
                else
                {
                    Fill(mid-232,475,464,38,navy,.9f);
                    Text(mid - 250, 476, 500, 35, game.bank >= game.quota ? "Квота выполнена   •   К лифту" : game.progress >= 3 ? "VIP открыт   •   Лимиты ×3" : "Контракт   /   " + Orbit.Names[game.task] + "   " + game.progress + " из 3    +2 билета", 16, gold);
                }
                float x = left < 0 ? 126 : (origin.x - safe.x) / scale, y = left < 0 ? 407 : 270 + (safe.center.y - origin.y) / scale;
                Disc(x, y, 69, cream, .17f);
                Disc(x + pad.x * 47, y - pad.y * 47, 27, teal, .84f);
                if(!Me.seated && Btn(17,92,139,Application.isMobilePlatform?"ЭМОЦИИ":"ЭМОЦИИ   Q",tile,43))
                {
                    emotesOpen=true;
                    return;
                }
                int row = 0;
                for (int i = 0; i < 6; i++)
                    if (i != seat && game.team[i] != null)
                    {
                        if (Btn(16, 143 + row++ * 43, 148, "ВИД  /  " + calls[i], tile, 38))
                            watch = i;
                    }

                if(!mapOpen && !game.AtLift(Me) && !game.AtShopCounter(Me)) Text(mid - 10, 260, 20, 20, "•", 18, teal);
            }
            else
                Board(mid);
            if (flash > Time.time)
            {
                float f = (flash - Time.time) / 1.35f;
                int hue = amount < 0 ? pink : teal;
                for (int i = 0; i < (amount == 0 ? 0 : 20); i++)
                {
                    float a = i * 2.4f;
                    float r = 35 + 100 * (1 - f);
                    Fill(mid + Mathf.Cos(a) * r, 179 + Mathf.Sin(a) * r * .6f, 4, 8, hue, f);
                }

                Rounded(mid-67,82+f*12,134,41,13,navy);
                Text(mid - 150, 80 + f * 12, 300, 45, amount == 0 ? "ВОЗВРАТ" : (amount > 0 ? "+" : "") + amount, 27, hue);
            }
        }

        float confirmEnd;
        bool mapOpen;
        // Draw each badge once at double resolution, then reuse its mipmaps in the HUD.
        readonly Texture2D[] badges=new Texture2D[Orbit.Goods.Length+Orbit.WardrobePieces];
        Texture2D Badge(int id)
        {
            if(badges[id]!=null)return badges[id];
            const int N=128;
            var tex=new Texture2D(N,N,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[N*N];
            const int ink=0x17142c, sun=0xffc458,light=0xfff1bc,bronze=0xc96b32,
                mint=0x50edcc,deep=0x187e87,blue=0x7e89ff,indigo=0x51459b,red=0xff657c;
            void Dot(float x,float y,float r,int color)
            {
                Color32 c=Tone(color);
                for(int j=Mathf.Max(0,(int)(y-r));j<=Mathf.Min(N-1,y+r);j++)
                    for(int k=Mathf.Max(0,(int)(x-r));k<=Mathf.Min(N-1,x+r);k++)
                        if((k-x)*(k-x)+(j-y)*(j-y)<=r*r)pixels[(N-1-j)*N+k]=c;
            }
            void Line(int x,int y,int a,int b,int w,int c)
            {
                int n=Mathf.Max(1,Mathf.Max(Mathf.Abs(a-x),Mathf.Abs(b-y)));
                for(int i=0;i<=n;i++)Dot(x+(a-x)*i/(float)n,y+(b-y)*i/(float)n,w*.5f,c);
            }
            void Poly(int color,params int[] points)
            {
                Color32 c=Tone(color);
                for(int y=0;y<N;y++)for(int x=0;x<N;x++)
                {
                    bool inside=false;
                    for(int a=0,b=points.Length-2;a<points.Length;b=a,a+=2)
                    {
                        int y1=points[a+1],y2=points[b+1];
                        if((y1>y)!=(y2>y) && x<points[a]+(points[b]-points[a])*(y-y1)/(float)(y2-y1))inside=!inside;
                    }
                    if(inside)pixels[(N-1-y)*N+x]=c;
                }
            }
            void Star(int x,int y,int r,int c)
            {
                int h=r/3;
                Poly(c,x,y-r,x+h,y-h,x+r,y,x+h,y+h,x,y+r,x-h,y+h,x-r,y,x-h,y-h);
            }
            void Coin(int x,int y,int r)
            {
                Dot(x,y+5,r+2,ink);Dot(x,y+4,r,bronze);Dot(x,y,r,light);
                Dot(x,y,r-4,sun);Dot(x,y,r-10,bronze);Dot(x,y+2,r-13,sun);
                Star(x,y,r/2,light);
            }
            Dot(64,64,57,ink);
            if(id==Orbit.Shield || id==Orbit.Insurance)
            {
                Poly(light,64,10,108,27,103,76,88,99,64,117,40,99,25,76,20,27);
                Poly(sun,64,12,107,28,102,76,88,98,64,116);
                Poly(deep,64,21,98,33,94,73,82,93,64,106,46,93,34,73,30,33);
                Poly(mint,64,21,64,106,46,93,34,73,30,33);
                if(id==Orbit.Shield){Line(45,61,59,75,11,ink);Line(59,75,85,46,11,ink);}
                else Coin(65,61,26);
            }
            if(id==Orbit.Rewind)
            {
                Dot(66,64,42,indigo);Dot(66,64,35,ink);
                Line(66,64,66,41,7,light);Line(66,64,86,73,7,light);
                Dot(66,64,6,sun);
                for(int a=-118;a<178;a++)
                    Dot(66+46*Mathf.Cos(a*Mathf.Deg2Rad),64+46*Mathf.Sin(a*Mathf.Deg2Rad),5,mint);
                Poly(mint,13,44,27,12,47,44);
            }
            if(id==Orbit.Coin){Coin(64,61,45);Star(99,27,14,cream);Star(23,94,8,light);}
            if(id==Orbit.Profit)
            {
                for(int j=0;j<3;j++)for(int k=0;k<=j;k++)
                {
                    int x=20+j*32,y=102-k*13;
                    Poly(bronze,x,y,x+25,y,x+25,y+8,x,y+8);
                    Line(x+1,y,x+24,y,5,sun);
                }
                Line(20,69,47,43,10,mint);Line(47,43,66,56,10,mint);Line(66,56,96,26,10,mint);
                Poly(mint,77,18,108,14,104,46);
            }
            if(id==Orbit.Push)
            {
                Poly(blue,15,32,65,17,86,91,36,106);
                Poly(light,59,16,114,30,95,108,40,94);
                Line(58,51,91,59,9,indigo);Line(54,67,87,75,9,indigo);
            }
            if(id==Orbit.DoubleWin){Coin(47,46,33);Coin(80,79,33);Star(99,24,12,mint);}
            if(id==Orbit.Series)
            {
                Poly(bronze,12,39,42,61,64,21,86,61,116,39,100,98,28,98);
                Poly(sun,12,32,42,54,64,14,86,54,116,32,98,87,30,87);
                Star(64,65,16,red);
                Line(31,102,97,102,9,light);
                Dot(13,30,7,light);Dot(64,14,7,light);Dot(115,30,7,light);
            }
            if(id>=Orbit.Goods.Length)
            {
                int piece=id-Orbit.Goods.Length,kind=Orbit.ClothingCategory(piece),tone=StyleColors[Orbit.ClothingStyle(piece)-1];
                switch(kind)
                {
                    case 0: Poly(tone,29,76,34,45,49,39,80,39,95,47,100,76);Line(20,79,107,79,9,light);break;
                    case 1: for(int i=0;i<5;i++)Dot(32+i*16,63-Mathf.Abs(2-i)*5,18,tone);Line(35,78,93,78,12,tone);break;
                    case 2: Poly(tone,19,58,41,64,58,54,64,63,71,54,87,64,109,58,100,81,79,84,64,73,48,84,28,81);break;
                    case 3: Poly(tone,30,43,47,56,81,56,98,43,91,91,64,108,37,91);break;
                    case 4: Line(37,37,65,78,10,tone);Line(91,37,65,78,10,tone);Coin(64,87,19);break;
                    case 5: Poly(tone,31,37,51,29,64,48,77,29,97,37,93,100,35,100);Line(64,52,64,91,6,ink);break;
                    case 6: Dot(44,62,20,tone);Dot(83,62,20,tone);Dot(44,62,14,ink);Dot(83,62,14,ink);Line(63,60,66,60,7,light);break;
                }
            }
            else if(id>=Orbit.Relief)
            {
                switch(id)
                {
                    case Orbit.Relief: Coin(62,65,37);Line(42,62,57,78,9,mint);Line(57,78,84,52,9,mint);break;
                    case Orbit.Beacon: Poly(mint,50,31,78,31,88,87,41,87);Line(30,92,98,92,10,light);Star(64,45,23,sun);break;
                    case Orbit.Tonic: Poly(blue,34,34,94,34,83,101,45,101);Line(46,74,83,56,12,mint);Line(68,47,80,23,5,light);break;
                    case Orbit.Camera: Poly(light,23,49,41,49,46,38,77,38,84,49,105,49,105,91,23,91);Dot(63,67,17,indigo);Dot(63,67,10,blue);break;
                    case Orbit.Concert: Dot(75,44,25,mint);Line(59,59,32,92,16,blue);Line(64,40,80,51,5,indigo);break;
                    case Orbit.Dividend: Poly(sun,25,46,103,46,96,84,32,84);Star(64,65,16,indigo);break;
                    case Orbit.GamblePrize: Poly(red,34,27,95,38,84,100,24,88);Star(61,64,25,light);break;
                    case Orbit.GoldChip: Coin(64,64,46);Line(49,64,79,64,8,ink);Line(64,49,64,79,8,ink);break;
                    case Orbit.Overclock: Poly(sun,68,18,36,69,59,69,54,110,96,52,70,52);break;
                    case Orbit.Mystery: Poly(blue,24,46,64,29,104,46,104,86,64,104,24,86);Line(64,33,64,100,8,sun);Line(28,51,101,51,8,light);break;
                    case Orbit.Amplifier: Star(64,64,39,mint);Star(64,64,20,indigo);break;
                }
            }
            tex.SetPixels32(pixels);tex.Apply(true,true);
            return badges[id]=tex;
        }

        void DrawGoods(float mid)
        {
            Rounded(mid-293,135,586,319,16,navy);
            Text(mid-270,141,370,35, "СНАРЯЖЕНИЕ   /   ДЕНЬ "+game.round,19,cream,true);
            Text(mid+108,144,160,28,"БИЛЕТЫ   "+game.tickets,17,gold);
            for(int i=0;i<3;i++)
            {
                float x=mid-279+i*189;
                int item=game.Offer(i),price=Orbit.Prices[item];
                bool owned=game.Has(item),canBuy=!owned && game.tickets>=price;
                bool once=item==Orbit.Coin || item==Orbit.DoubleWin;
                int accent=item<2 || item==Orbit.Beacon || item==Orbit.Concert?teal:once?gold:0xc8afff;
                Rounded(x,181,180,258,11,tile);
                Text(x,188,180,20,item<2?"КОМАНДЕ":once?"ЛИЧНО  /  1 РАЗ":"ЛИЧНО  /  ДЕНЬ",12,accent);
                GUI.DrawTexture(new Rect(x+51,211,78,78),Badge(item));
                Text(x,288,180,30,Orbit.Goods[item],Orbit.Goods[item].Length>12?14:17,accent);
                Text(x+3,316,174,52,Orbit.Effects[item],14,cream);
                if(canBuy)
                {
                    if(Btn(x+9,378,162,"КУПИТЬ   /   "+price+" Б.",teal,48))Act(100+i);
                }
                else Text(x,378,180,48,owned?(Me.Packed(item)?"В СУМКЕ":"КУПЛЕНО"):"НУЖНО  "+price+" Б.",15,owned?teal:muted);
            }
        }

        int mapTarget=-1;
        static readonly int[] mapHues={0xeeb66b,0x57cbb4,0xbb95f0,0xf48091,0xffd38b,0x82b8ff,0xeeb171};
        int MapHue(int id)=>mapHues[Orbit.Kind(id)%mapHues.Length];

        void DrawMap(float mid)
        {
            const float side=336, zTop=153, units=side/42;
            float xLeft=mid-315;
            float Mx(float x)=>xLeft+side*.5f+x*units;
            float Mz(float z)=>zTop+side*.5f-z*units;
            Rounded(mid-335,98,670,413,14,navy);
            Text(mid-315,105,514,40,"ЭТАЖ "+game.level+"   /   "+Orbit.Titles[game.level-1].ToUpper(),20,gold,true);
            if(Btn(mid+213,106,101,"ЗАКРЫТЬ",tile,36)){mapOpen=false;return;}
            Fill(xLeft,zTop,side,side,0x34304c);
            for(int i=-15;i<=15;i+=5)
            {
                Fill(Mx(i),zTop,1,side,0x4a4260);
                Fill(xLeft,Mz(i),side,1,0x4a4260);
            }
            foreach(var wall in Floor.Blocks)
                Fill(Mx(wall.x-wall.w*.5f),Mz(wall.z+wall.d*.5f),wall.w*units,wall.d*units,0x19172b);
            Text(Mx(-3.9f),Mz(-19.8f)-14,64,27,"ЛИФТ",13,cream);
            bool[] listed=new bool[Orbit.Names.Length];
            float row=156;
            foreach(int id in Orbit.Floors[game.level-1])
            {
                int kind=Orbit.Kind(id);
                float x=Mx(Orbit.X[id]),z=Mz(Orbit.Z[id]);
                if(id==mapTarget)Disc(x,z,12,cream,.9f);
                int tone=MapHue(id);
                Disc(x,z,8,game.tables[id].Busy?muted:tone,1);
                if(GUI.Button(new Rect(x-11,z-11,22,22),GUIContent.none,GUIStyle.none)){mapTarget=id;mapOpen=false;return;}
                if(listed[kind])continue;
                listed[kind]=true;
                int open=0,target=id;
                float best=float.MaxValue;
                foreach(int option in Orbit.Floors[game.level-1])
                {
                    if(Orbit.Kind(option)!=kind || game.tables[option].Busy ||
                        (Orbit.Multiplier(option)>1 && game.progress<3))continue;
                    open++;
                    float distance=Orbit.Dist(Me.x,Me.z,option);
                    if(distance<best){best=distance;target=option;}
                }
                Disc(mid+46,row+10,4,tone,1);
                if(Btn(mid+55,row,250,Orbit.Names[kind]+"   ·   "+open,open==0?navy:tile,20))
                {mapTarget=target;mapOpen=false;return;}
                row+=23;
            }
            for(int i=0;i<6;i++)
            {
                var player=game.team[i];
                if(player==null)continue;
                float x=Mx(player.x),z=Mz(player.z);
                Disc(x,z,i==seat?7:5,Hall.Ink,1);
                Disc(x,z,i==seat?4:3,i==seat?cream:colors[i],1);
            }
            Text(mid+35,465,286,29,"Число справа — свободные места",13,muted);
        }

        Texture2D circle;
        void Disc(float x, float y, float r, int c, float opacity)
        {
            if (circle == null)
            {
                circle = new Texture2D(128, 128);
                for (int j = 0; j < 128; j++)
                    for (int i = 0; i < 128; i++)
                        circle.SetPixel(i, j, (new Vector2(i - 63.5f, j - 63.5f)).magnitude < 63 ? Color.white : Color.clear);
                circle.Apply();
            }

            Color tint = Tone(c);
            tint.a = opacity;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(x - r, y - r, 2 * r, 2 * r), circle);
            GUI.color = Color.white;
        }

        void Markers(float mid)
        {
            void Mark(Vector3 p, string s, int color, float w)
            {
                if(Vector3.Distance(cam.transform.position,p)>12) return;
                var v = cam.WorldToScreenPoint(p);
                if (v.z < .35f)
                    return;
                Vector2 a = GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(v.x, Screen.height - v.y, 0));
                if (a.y < 85 || a.y > 475)
                    return;
                Fill(a.x - w / 2, a.y - 14, w, 28, navy, .9f);
                Text(a.x - w / 2, a.y - 14, w, 28, s, 15, color);
            }

            if(!game.AtLift(Me))
            {
                Vector3 toLift=new Vector3(-Me.x,0,-19-Me.z);
                float angle=Mathf.DeltaAngle(yaw,Mathf.Atan2(toLift.x,toLift.z)*Mathf.Rad2Deg);
                string direction=Mathf.Abs(angle)<20?"↑":Mathf.Abs(angle)>155?"↓":angle>0?"→":"←";
                Rounded(width-364,128,171,34,8,navy);
                Text(width-364,128,171,34,direction+"  ЛИФТ   "+Mathf.RoundToInt(toLift.magnitude)+" м",15,gold);
            }
            if (game.beacon >= 0)
                Mark(BatteryLocation + Vector3.up, "ЖЕТОН +"+game.TokenValue, gold, 139);
            int nearest=Orbit.Near(Me.x,Me.z,game.level);
            if(mapTarget>=0 && (nearest==mapTarget || !game.Available(mapTarget)))mapTarget=-1;
            if(mapTarget>=0)
            {
                Vector3 direction=Centre(mapTarget)-new Vector3(Me.x,1.09f,Me.z);
                float heading=Mathf.DeltaAngle(yaw,Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg);
                string arrow=Mathf.Abs(heading)<18?"↑":Mathf.Abs(heading)>155?"↓":heading>0?"→":"←";
                Rounded(mid-136,108,272,34,8,navy);
                Text(mid-136,108,272,34,arrow+"   "+Orbit.Names[Orbit.Kind(mapTarget)]+"   "+Mathf.RoundToInt(direction.magnitude)+" м",15,MapHue(mapTarget));
                Mark(Centre(mapTarget)+Vector3.up*2,Orbit.Names[Orbit.Kind(mapTarget)],MapHue(mapTarget),170);
            }
            if(game.Available(nearest)) Mark(Centre(nearest)+Vector3.up*1.85f,Orbit.Names[Orbit.Kind(nearest)],gold,138);
            for (int i = 0; i < 6; i++)
                if (actors[i].gameObject.activeSelf)
                    Mark(actors[i].position + Vector3.up * 2.15f, calls[i], colors[i], 96);
        }

        int highLowThreshold=6;
        void ShowTotals(Play p)
        {
            for(int row=0;row<2;row++)
            {
                int score=rig.visibleScore[row];
                if(score==0)continue;
                var pixel=cam.WorldToScreenPoint(rig.scoreAnchor[row]);
                if(pixel.z<=0)continue;
                var anchor=GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(pixel.x,Screen.height-pixel.y,0));
                if(anchor.y<155 || anchor.y>355)continue;
                float x=Mathf.Max(222,anchor.x-80),y=anchor.y-27;
                int tint=score>21?0xff7589:score==21?0xfdd266:row==0?teal:gold;
                string who=row==1?"ДИЛЕР":p.owner==seat?"ВЫ":p.owner<6?calls[p.owner]:"ГОСТЬ";
                Rounded(x,y+2,66,55,12,0x071c1d);
                Rounded(x,y,66,55,12,tint);
                Rounded(x+1.5f,y+1.5f,63,52,11,navy);
                Text(x,y+3,66,18,who,12,cream);
                Text(x,y+17,66,34,score.ToString(),25,tint);
            }
        }

        void Board(float m)
        {
            bool viewing = watch >= 0;
            var g = viewing ? game.team[watch] : Me;
            if (g == null)
                return;
            int id = Orbit.Near(g.x, g.z,game.level);
            int t=Inside && game.Available(id)?Orbit.Kind(id):-1;
            if (Btn(width - 162, 471, 147, viewing ? "НАЗАД" : "ОТОЙТИ", tile, 48))
            {
                atTable = false;
                watch = -1;
                return;
            }

            if (t < 0)
                return;
            active=id;
            int factor=Orbit.Multiplier(id);
            if(factor>1 && game.progress<3){ Text(m-280,453,560,60,"VIP   /   Выполните контракт команды",20,gold); return; }
            string title = (viewing ? calls[watch] + "   /   " : "") + Orbit.Names[t];
            var p = game.tables[id];
            if(t!=4 || viewing)
            {
                int w=213;
                Fill(14,83,w,46,navy,.94f);
                Fill(14,83,3,46,gold);
                Text(26,83,w-13,p.owner<0?46:23,title,15,gold,true);
            }
            if(t==4 && viewing)return;
            if (p.owner >= 0)
            {
                string owner = p.owner < 6 ? calls[p.owner] : "ГОСТЬ";
                string status = owner + (p.free?" • ФРИБЕТ ":"  •  ") + p.bet;
                if (!p.Moving)
                {
                    if (p.gross >= 0)
                        status += "    " + (p.gross > p.bet ? "+" : "") + (p.gross - p.bet);
                }

                if(t==1)ShowTotals(p);
                Text(26, 104, 197, 23, status, 14, cream, true);
            }

            if(!viewing && t!=4 && g.stake==0 && RegisterInput(id))return;
            if(Orbit.IsBoard(t)){BoardButtons(id,m,viewing);return;}
            if(t>=7)
            {
                Rounded(m-217,481,434,37,9,navy);
                string info=p.owner>=0 && !p.Moving?p.cards:rules[t-7];
                if(t==Orbit.Plinko && p.Moving)info="В полёте  "+p.Airborne+"   •   "+(p.owner!=seat?"Автомат занят":p.Airborne>=Play.DropLimit?"Лимит шаров":"Нажмите ещё раз для броска");
                Text(m-215,481,430,37,info,16,gold);
            }
            if(t==2 && Me.inventory==0 && Me.perks==0 && game.shields==0)
            {
                float x=width-201;
                Panel(x,158,187,game.level==6?180:144);
                Text(x,164,187,27,"5 ЛИНИЙ",16,gold);
                Text(x,192,187,25,"Слева направо",14,muted);
                Text(x+12,220,162,23,"Пара",15,cream,true);
                Text(x+118,220,58,23,"×2",16,teal);
                Text(x+12,246,162,23,"Тройка",15,cream,true);
                Text(x+118,246,58,23,game.level>=5?"×30":"×22",16,teal);
                Text(x,271,187,23,"от ставки на линию",13,muted);
                if(game.level==6)Text(x,300,187,28,"Джекпот  "+game.jackpot,15,gold);
            }
            if(t==3 && p.added==4 && p.owner>=0 && !p.Moving)
                Text(m-180,476,360,42,p.cards,17,gold);
            if(t==7 && !viewing && !p.Busy)
            {
                if(Btn(m-135,430,43,"−",tile,41))highLowThreshold=Mathf.Max(2,highLowThreshold-1);
                if(Btn(m+92,430,43,"+",tile,41))highLowThreshold=Mathf.Min(11,highLowThreshold+1);
                Text(m-91,430,182,41,"ПОРОГ   "+Orbit.Ranks[highLowThreshold],17,gold);
            }
            if (!p.Moving && p.owner>=0 && (t==5 || t==6))
                Text(m-185,90,370,35,t==5?"Сектор ×"+(Orbit.Prizes[p.a]==0?"0.2":Orbit.Prizes[p.a].ToString()):"Победитель № "+(p.a+1),19,gold);
            if (viewing || (p.Moving && t!=Orbit.Plinko && !(t==Orbit.Crash && p.owner==seat && p.gross<0)))
                return;
            if(promptUntil>Time.time)Text(m-265,435,530,50,prompt,18,gold);
            string instruction=t==0?"На поле   "+total+"   •   Выберите ставки и нажмите «Пуск»":
                t==1 && g.stake>0?"Ваш ход   /   "+Mathf.CeilToInt(g.handTime)+" с":
                t==6?"Утка № "+(runner+1)+"   /   Выберите дорожку и нажмите «Старт»":"";
            if(instruction!="")
            {
                Fill(m-241,484,482,37,navy,.9f);
                Text(m-241,484,482,37,instruction,16,cream);
            }
            var ev=Event.current;
            if(ev.type!=EventType.MouseDown || ev.button!=0 || ev.mousePosition.y<82 || ev.mousePosition.y>527)return;
            Vector3 pixel=GUI.matrix.MultiplyPoint3x4(ev.mousePosition);
            var ray=cam.ScreenPointToRay(new Vector3(pixel.x,Screen.height-pixel.y,0));
            var hit=FindPad(id,ray);
            if(hit!=null){PressPad(id,hit);ev.Use();}
        }
    }
}
#endif
