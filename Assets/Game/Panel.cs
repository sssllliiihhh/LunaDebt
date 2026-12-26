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
            if (!atTable && watch < 0 && Inside)Markers();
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

            if (game.bonus > 0 && game.collector >= 0)
                Text(mid - 220, 80, 440, 32, calls[game.collector] + "   •   ЖЕТОН   +"+game.TokenValue, 16, gold);
            if (watch < 0 && !atTable)
            {
                if(Btn(width-154,286,137,fast?"БЕГ   •   ВКЛ":"СПРИНТ",fast?teal:tile,50))sprintButton=!sprintButton;
                if(Btn(width-154,348,137,"ПРЫЖОК",tile,55))Act(91);
                int t=Inside?Orbit.Near(Me.x,Me.z,game.level):-1;
                if(!game.Available(t))t=-1;
                if(Inside && Btn(width-185,145,171,game.RoomName(Floor.Room(Me.x,Me.z))+"   ◇",tile,39)) mapOpen=!mapOpen;
                if(mapOpen && !Orbit.AtElevator(Me)) DrawMap(mid);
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
                    string hint=game.route==Stop.Home?"Лавка слева   •   Лимузин во дворе":game.route==Stop.Entrance?"Пройдите к лифту":"Сядьте в лимузин у выхода";
                    if(game.AtShop(Me))hint="Запас времени   "+Mathf.RoundToInt(game.seconds)+" с    •    Щиты   "+game.shields;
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
                    Rounded(mid-227,473,454,40,10,navy);
                    Text(mid-225,473,450,40,hint,16,gold);
                    if(game.AtShop(Me))
                    {
                        DrawGoods(mid);
                    }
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
                if(Btn(17,92,96,"ПРИВЕТ",tile,40))Act(90);
                if(Btn(121,92,96,"ТАНЕЦ",tile,40))Act(92);
                int row = 0;
                for (int i = 0; i < 6; i++)
                    if (i != seat && game.team[i] != null)
                    {
                        if (Btn(16, 143 + row++ * 43, 148, "ВИД  /  " + calls[i], tile, 38))
                            watch = i;
                    }

                if(!mapOpen && !game.AtLift(Me) && !game.AtShop(Me)) Text(mid - 10, 260, 20, 20, "•", 18, teal);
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
        void DrawGoods(float mid)
        {
            Panel(mid-275,188,550,257,teal);
            Text(mid-255,198,347,30,"ЛАВКА   /   ДЕНЬ "+game.round,20,cream,true);
            Text(mid+99,199,158,28,"БИЛЕТЫ   "+game.tickets,17,gold);
            Text(mid-255,226,489,23,"Общий запас команды  •  Новые товары завтра",14,muted,true);
            for(int i=0;i<3;i++)
            {
                float x=mid-260+i*176;
                int item=game.Offer(i),price=Orbit.Prices[item];
                bool owned=game.Has(item),canBuy=!owned && game.tickets>=price;
                int accent=i==0?teal:i==1?gold:0xdf9dff;
                Rounded(x,260,168,170,11,tile);
                Rounded(x+57,268,54,4,2,accent);
                Text(x,278,168,30,Orbit.Goods[item],17,accent);
                Text(x+4,308,160,55,Orbit.Effects[item],15,cream);
                if(canBuy)
                {
                    if(Btn(x+8,372,152,"КУПИТЬ   /   "+price+" Б.",teal,46))Act(100+i);
                }
                else Text(x,372,168,46,owned?"КУПЛЕНО":"НУЖНО  "+price+" Б.",15,owned?teal:muted);
            }
        }

        void DrawMap(float mid)
        {
            Fill(mid-217,99,434,340,navy,.98f);
            for(int i=0;i<9;i++)
            {
                float x=mid-207+138*(i%3), y=117+104*(2-i/3);
                Fill(x,y,134,98,i==Floor.Room(Me.x,Me.z)?0x643443:tile,1);
                Text(x,y+4,134,26,game.RoomName(i),game.RoomName(i).Length>12?11:14,gold);
                for(int j=0;j<6;j++)
                {
                    var g=game.team[j];
                    if(g==null || Floor.Room(g.x,g.z)!=i)continue;
                    float z=i<3?-15:i<6?0:15;
                    Disc(x+67+(g.x-14*(i%3-1))*8,y+60-(g.z-z)*(z==0?3.4f:5),j==seat?7:5,j==seat?cream:colors[j],1);
                }
            }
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

        void Markers()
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
                Rounded(width-185,190,171,34,8,navy);
                Text(width-185,190,171,34,direction+"  ЛИФТ   "+Mathf.RoundToInt(toLift.magnitude)+" м",15,gold);
            }
            if (game.beacon >= 0)
                Mark(BatteryLocation + Vector3.up, "ЖЕТОН +"+game.TokenValue, gold, 139);
            int nearest=Orbit.Near(Me.x,Me.z,game.level);
            if(game.Available(nearest)) Mark(Centre(nearest)+Vector3.up*1.85f,Orbit.Names[Orbit.Kind(nearest)],gold,138);
            for (int i = 0; i < 6; i++)
                if (actors[i].gameObject.activeSelf)
                    Mark(actors[i].position + Vector3.up * 2.15f, calls[i], colors[i], 96);
        }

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
                string status = owner + "  •  " + p.bet;
                if (!p.Moving)
                {
                    if (p.gross >= 0)
                        status += "    " + (p.gross > p.bet ? "+" : "") + (p.gross - p.bet);
                }

                if(t==1)ShowTotals(p);
                Text(26, 104, 197, 23, status, 14, cream, true);
            }

            if(t>=7)
            {
                Rounded(m-217,481,434,37,9,navy);
                Text(m-215,481,430,37,p.owner>=0 && !p.Moving?p.cards:rules[t-7],16,gold);
            }
            if(t==2)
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
            if(!viewing && t!=4 && g.stake==0 && RegisterInput(id))return;
            if (!p.Moving && p.owner>=0 && (t==5 || t==6))
                Text(m-185,90,370,35,t==5?"Сектор ×"+Orbit.Prizes[p.a]:"Победитель № "+(p.a+1),19,gold);
            if (viewing || p.Moving)
                return;
            if(promptUntil>Time.time)Text(m-265,435,530,50,prompt,18,gold);
            string instruction=t==0?"На поле   "+total+"   •   Выберите ставки и нажмите «Пуск»":
                t==1 && g.stake>0?"Ваш ход   /   "+Mathf.CeilToInt(g.handTime)+" с":
                t==6?"Машина № "+(runner+1)+"   /   Выберите дорожку и нажмите «Старт»":"";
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
