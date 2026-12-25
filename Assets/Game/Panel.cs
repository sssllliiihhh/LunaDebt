#if UNITY_5_3_OR_NEWER
using UnityEngine;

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

        bool Btn(float x, float y, float w, string value, int col = tile, float h = 46)
        {
            Rect r = new Rect(x, y, w, h);
            Fill(x, y, w, h, col, r.Contains(Event.current.mousePosition) ? .8f : 1);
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
                Text(56, 141, 340, 27, "Верните долг до закрытия казино", 17, muted, true);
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

                Text(55, 245, 350, 22, "СЕРВЕР В ЛОКАЛЬНОЙ СЕТИ", 13, muted, true);
                host = GUI.TextField(new Rect(55, 273, 350, 41), host, 90, field);
                if (Btn(55, 325, 350, "СОЗДАТЬ КОМНАТУ    /    2–6"))
                    Connect(true);
                code = GUI.TextField(new Rect(55, 382, 140, 46), code, 6, field);
                if (Btn(205, 382, 200, "ВОЙТИ ПО КОДУ", gold) && code.Length == 6)
                    Connect(false);
                Text(46, 440, 370, 46, notice == "" ? "Только виртуальные фишки" : notice, 14, notice == "" ? muted : pink);
                return;
            }

            if (Me == null)
                return;
            if (game.phase != 1)
            {
                Panel(mid - 250, 72, 500, 398);
                Text(mid - 240, 94, 480, 58, game.phase == 0 ? "КОД   " + code : game.phase == 2 ? "ДОЛГ ЗАКРЫТ" : "СМЕНА ОКОНЧЕНА", 34, game.phase == 3 ? pink : teal);
                Text(mid - 235, 151, 470, 32, game.phase == 0 ? "Один банк на всех   /   5 минут" : "Остаток долга   " + game.debt + "     Банк   " + game.bank, 18);
                for (int i = 0; i < 6; i++)
                    if (game.team[i] != null)
                        Text(mid - 210 + i % 3 * 140, 204 + i / 3 * 44, 140, 44, calls[i] + (seat == i ? " •" : ""), 17, colors[i]);
                if (seat == game.Leader && (wire == null || game.Count >= 2))
                {
                    if (Btn(mid - 204, 320, 408, game.phase == 2 ? "СЛЕДУЮЩАЯ СМЕНА" : "НАЧАТЬ", teal))
                        Begin();
                }
                else
                    Text(mid - 210, 320, 420, 46, game.Count < 2 ? "Ждём второго игрока" : "Ведущий начнёт смену");
                if (Btn(mid - 204, 382, 408, "В МЕНЮ"))
                    Exit();
                return;
            }

            if (!atTable && watch < 0)
                Markers();
            int sec = Mathf.Max(0, Mathf.CeilToInt(game.seconds));
            Panel(14, 12, 330, 66, teal);
            Text(20, 17, 148, 22, "ОБЩИЙ БАНК", 12, muted);
            Text(20, 37, 148, 38, game.bank.ToString(), 25, teal);
            Text(167, 17, 161, 22, "ДОЛГ", 12, muted);
            Text(167, 37, 161, 38, game.debt.ToString(), 25, gold);
            Panel(mid - 94, 12, 188, 66, sec < 40 ? pink : gold);
            Text(mid - 92, 14, 184, 37, (sec / 60) + ":" + (sec % 60).ToString("00"), 26, sec < 40 ? pink : cream);
            Text(mid - 94, 51, 188, 22, events[game.flux], 14, muted);
            Fill(mid - 94, 75, 188 * Mathf.Clamp01(game.shift / 30), 3, teal);
            Panel(width - 259, 12, 184, 56, gold);
            Text(width - 258, 16, 182, 25, "ЭТАЖ " + game.round + "   •   БИЛЕТЫ " + game.tickets, 14, gold);
            Text(width - 258, 39, 182, 25, "ЗАЩИТА  ×" + game.shields, 13, teal);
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
                Text(mid - 220, 80, 440, 32, calls[game.collector] + "   •   ЖЕТОН   +35", 16, gold);
            if (watch < 0 && !atTable)
            {
                int t = Orbit.Near(Me.x, Me.z);
                if(Btn(width-185,145,171,Floor.Rooms[Floor.Room(Me.x,Me.z)]+"   ◇",tile,39)) mapOpen=!mapOpen;
                if(mapOpen) DrawMap(mid);
                if (t < 0 && !InReach && !Orbit.AtCashier(Me))
                    Fill(mid - 232, 475, 464, 38, navy, .9f);
                if (Orbit.AtBoss(Me))
                {
                    if (Btn(mid - 216, 445, 202, "ЩИТ  /  2 БИЛ."))
                        Act(82);
                    if (Btn(mid + 4, 445, 202, "+18 С  /  2 БИЛ."))
                        Act(83);
                }
                else if (Orbit.AtCashier(Me))
                {
                    if (Btn(width - 242, 339, 222, "ВНЕСТИ   " + Mathf.Min(game.bank, game.debt), gold, 60))
                        Act(80);
                }
                else if (InReach)
                {
                    if (Btn(width - 258, 421, 230, "ЗАБРАТЬ   +35", gold, 65))
                        Act(81);
                }
                else if (t >= 0)
                {
                    if (Btn(width - 258, 421, 230, Orbit.Names[Orbit.Kind(t)] + "   ›", teal, 65))
                        atTable = true;
                }
                else
                    Text(mid - 250, 476, 500, 35, game.bank >= game.debt ? "Внесите долг в кассе на северо-востоке" : game.progress >= 3 ? "VIP открыт   •   Ставки ×3" : "Контракт   /   " + Orbit.Names[game.task] + "   " + game.progress + " из 3    +2 билета", 16, gold);
                float x = left < 0 ? 126 : (origin.x - safe.x) / scale, y = left < 0 ? 407 : 270 + (safe.center.y - origin.y) / scale;
                Disc(x, y, 69, cream, .17f);
                Disc(x + pad.x * 47, y - pad.y * 47, 27, teal, .84f);
                for (int i = 0; i < 3; i++)
                    if (Btn(17 + i * 102, 92, 96, i == 0 ? "ПРИВЕТ" : i == 1 ? "ПРЫЖОК" : "ТАНЕЦ", tile, 40))
                        Act(90 + i);
                int row = 0;
                for (int i = 0; i < 6; i++)
                    if (i != seat && game.team[i] != null)
                    {
                        if (Btn(16, 143 + row++ * 43, 148, "ВИД  /  " + calls[i], tile, 38))
                            watch = i;
                    }

                Text(mid - 10, 260, 20, 20, "•", 18, teal);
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

                Text(mid - 150, 80 + f * 12, 300, 45, amount == 0 ? "ВОЗВРАТ" : (amount > 0 ? "+" : "") + amount, 27, hue);
            }
        }

        bool mapOpen;
        void DrawMap(float mid)
        {
            Fill(mid-217,99,434,340,navy,.98f);
            for(int i=0;i<9;i++)
            {
                float x=mid-207+138*(i%3), y=117+104*(2-i/3);
                Fill(x,y,134,98,i==Floor.Room(Me.x,Me.z)?0x643443:tile,1);
                Text(x,y+4,134,26,Floor.Rooms[i],14,gold);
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
                if(Floor.Room(p.x,p.z)!=Floor.Room(Me.x,Me.z)) return;
                var v = cam.WorldToScreenPoint(p);
                if (v.z < .35f)
                    return;
                Vector2 a = GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(v.x, Screen.height - v.y, 0));
                if (a.y < 85 || a.y > 475)
                    return;
                Fill(a.x - w / 2, a.y - 14, w, 28, navy, .9f);
                Text(a.x - w / 2, a.y - 14, w, 28, s, 15, color);
            }

            Mark(new Vector3(14,2.6f,17),"КАССА",gold,144);
            Mark(new Vector3(0,2.6f,16),"ДИРЕКТОР",gold,144);
            if (game.beacon >= 0)
                Mark(BatteryLocation + Vector3.up, "ЖЕТОН +35", gold, 139);
            int nearest=Orbit.Near(Me.x,Me.z);
            if(nearest>=0) Mark(Centre(nearest)+Vector3.up*1.85f,Orbit.Names[Orbit.Kind(nearest)],gold,138);
            for (int i = 0; i < 6; i++)
                if (actors[i].gameObject.activeSelf)
                    Mark(actors[i].position + Vector3.up * 2.15f, calls[i], colors[i], 96);
        }

        readonly Transform[] chips = new Transform[3];
        readonly int[] bets =
        {
            20,
            50,
            100
        };
        readonly int[] chipColors =
        {
            0x268eab,
            0xbf305b,
            0x7540bb
        };
        void SetControls(int t, bool active)
        {
            bool show = active && t >= 0 && t != 4 && !game.tables[t].Busy && Me.stake == 0;
            int id=t;
            t=Orbit.Kind(id);
            for (int i = 0; i < 3; i++)
            {
                if (!show)
                {
                    if (chips[i] != null)
                        chips[i].gameObject.SetActive(false);
                    continue;
                }

                if (chips[i] == null)
                {
                    var h = new Hall();
                    h.Ring(System.Numerics.Vector3.Zero, .16f, 0, .043f, chipColors[i], 32, Hall.Ice);
                    h.Ring(Hall.U * .044f, .137f, 0, .005f, chipColors[i], 36);
                    h.Ring(Hall.U * .05f, .12f, .115f, 0, Hall.Gold, 36);
                    chips[i] = MeshObject("Stake " + bets[i], h);
                }

                var chip = chips[i];
                chip.gameObject.SetActive(true);
                float k = t == 2 ? .465f : t == 3 ? .8f : t == 0 ? 1.05f : .96f;
                chip.position = Centre(id) + (t == 2 ? new Vector3(-.823f, .595f - i * .20f, -.81f) : new Vector3((t == 0 ? -1.235f : t == 1 ? -1.03f : -.866f), .044f, (.275f - i * .395f) * k));
                chip.rotation = t == 2 ? Quaternion.Euler(-90, 0, 0) : Quaternion.identity;
                chip.localScale = Vector3.one * k * (stake == bets[i] ? 1.16f : .94f);
            }
        }

        void Board(float m)
        {
            bool viewing = watch >= 0;
            var g = viewing ? game.team[watch] : Me;
            if (g == null)
                return;
            int id = Orbit.Near(g.x, g.z);
            int t=Orbit.Kind(id);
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
            Fill(14, 83, t == 1 ? 340 : 177, 54, navy, .88f);
            Text(23, 83, 326, 29, title, 16, gold, true);
            if (t == 4)
            {
                if (game.charge > 0)
                    Text(m - 210, 465, 420, 48, "Чаевые через   " + Mathf.CeilToInt(game.charge) + " с", 18);
                else if (!viewing && Btn(m - 160, 466, 320, "ЗАБРАТЬ   +75", teal))
                    Act(0);
                return;
            }

            var p = game.tables[id];
            if (p.owner >= 0)
            {
                string owner = p.owner < 6 ? calls[p.owner] : "ГОСТЬ";
                string status = owner + "  •  " + p.bet;
                if (!p.Moving)
                {
                    if (t == 1)
                        status += "    Вы  " + Orbit.Score(p.cards) + "   /   Дилер  " + Orbit.Score(p.dealer);
                    if (p.gross >= 0)
                        status += "    " + (p.gross > p.bet ? "+" : "") + (p.gross - p.bet);
                }

                Text(23, 108, 320, 27, status, 14, cream, true);
            }

            if (viewing || p.Moving)
                return;
            // Map a tap on the actual table plane into its local coordinates.
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && ev.button == 0 && ev.mousePosition.y > 140 && ev.mousePosition.y < 445)
            {
                var px = GUI.matrix.MultiplyPoint3x4(ev.mousePosition);
                Ray ray = cam.ScreenPointToRay(new Vector3(px.x, Screen.height - px.y, 0));
                float height = t == 0 ? 1.16f : t == 1 ? 1.22f : 1.25f;
                if (new Plane(Vector3.up, new Vector3(0, height, 0)).Raycast(ray, out float reach))
                {
                    Vector3 local = ray.GetPoint(reach) - Centre(id);
                    if (t == 1 && Mathf.Abs(local.x - .843f) < .21f && Mathf.Abs(local.z - .39f) < .27f && (g.stake > 0 || (!p.Busy && game.bank >= stake * factor)))
                    {
                        Act(g.stake > 0 ? 1 : 0);
                        ev.Use();
                        return;
                    }

                    if (t == 0 && !p.Busy)
                    {
                        Vector3 d = rotor.InverseTransformDirection(local);
                        float radius = new Vector2(d.x, d.z).magnitude;
                        if (radius >= .45f && radius <= 1)
                        {
                            int pocket = Mathf.RoundToInt(Mathf.Atan2(d.x, -d.z) * 37 / (2 * Mathf.PI));
                            number = Props.Wheel[(pocket + 37) % 37];
                            AudioSource.PlayClipAtPoint(click, rotor.position);
                            ev.Use();
                            return;
                        }
                    }
                }
            }

            if (g.stake > 0)
            {
                if (t != 1)
                {
                    Text(m - 240, 460, 480, 40, "Вернитесь к раздаче блэкджека");
                    return;
                }

                if (Btn(m - 248, 464, 191, "ЕЩЁ", teal, 52))
                    Act(1);
                Text(m - 55, 464, 110, 52, Mathf.CeilToInt(g.handTime) + " с", 19);
                if (Btn(m + 57, 464, 191, "ХВАТИТ", gold, 52))
                    Act(2);
                return;
            }

            if (p.Busy)
                return;
            for (int i = 0; i < 3; i++)
            {
                if (chips[i] == null || !chips[i].gameObject.activeSelf)
                    continue;
                var screen = cam.WorldToScreenPoint(chips[i].position + chips[i].up * .05f);
                if (screen.z <= 0)
                    continue;
                var v = GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(screen.x, Screen.height - screen.y, 0));
                Text(v.x - 37, v.y - 21, 74, 42, (bets[i]*factor).ToString(), 18, bets[i] == stake ? gold : cream);
                if (GUI.Button(new Rect(v.x - 35, v.y - 26, 70, 52), GUIContent.none, GUIStyle.none))
                {
                    stake = bets[i];
                    AudioSource.PlayClipAtPoint(click, chips[i].position);
                }
            }

            if (game.bank < stake * factor)
            {
                Text(m - 285, 462, 570, 55, "Не хватает фишек. Заберите чаевые в баре", 17, pink);
                return;
            }

            if (t == 0 || t == 3)
            {
                if (t == 3)
                {
                    for (int j = 0; j < 2; j++)
                    {
                        var pixel = cam.WorldToScreenPoint(dice[j].position);
                        var point = GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(pixel.x, Screen.height - pixel.y, 0));
                        if (GUI.Button(new Rect(point.x - 51, point.y - 49, 102, 98), GUIContent.none, GUIStyle.none))
                        {
                            Act(j);
                            return;
                        }
                    }

                    Text(m - 232, 404, 464, 42, "Левый кубик  < 7     •     Правый  > 7", 15, cream);
                }

                if (Btn(m - 290, 464, 177, t == 0 ? "КРАСНОЕ" : "МЕНЬШЕ 7", pink, 53))
                    Act(0);
                if (Btn(m - 102, 464, 177, t == 0 ? "ЧЁРНОЕ" : "БОЛЬШЕ 7", tile, 53))
                    Act(1);
                if (Btn(m + 86, 464, 178, t == 0 ? "№ " + number + "   ×36" : "РОВНО 7", teal, 53))
                    Act(t == 0 ? number + 2 : 2);
                if (t == 0)
                {
                    if (Btn(m + 242, 222, 63, "+", tile))
                        number = (number + 1) % 37;
                    Text(m + 242, 268, 63, 41, number.ToString(), 22, gold);
                    if (Btn(m + 242, 309, 63, "−", tile))
                        number = (number + 36) % 37;
                }
            }
            else
            {
                if (Btn(m - 153, 464, 306, (t == 1 ? "РАЗДАТЬ" : "КРУТИТЬ") + "   /   " + stake * factor, teal, 53))
                    Act(0);
                if (t == 2)
                {
                    var lever = cam.WorldToScreenPoint(Centre(2) + new Vector3(0, .06f, -.59f));
                    var v = GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(lever.x, Screen.height - lever.y, 0));
                    if (GUI.Button(new Rect(m - 188, 163, 376, 208), GUIContent.none, GUIStyle.none))
                        Act(0);
                    if (v.y < 439 && GUI.Button(new Rect(v.x - 107, v.y - 25, 214, 50), GUIContent.none, GUIStyle.none))
                        Act(0);
                }
            }
        }
    }
}
#endif
