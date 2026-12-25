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
                Text(55, 48, 347, 27, "O R B I T A L    /    0 7", 14, gold, true);
                Text(52, 71, 364, 72, "LUNA DEBT", 53, cream, true);
                Text(56, 141, 340, 27, "Верните долг до закрытия станции", 17, muted, true);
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
                Text(mid - 235, 151, 470, 32, game.phase == 0 ? "Один банк на всех   /   4 минуты" : "Остаток долга   " + game.debt + "     Банк   " + game.bank, 18);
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
            if (Btn(width - 185, 15, 112, "ВЗНОС", gold))
                Act(80);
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
                Text(mid - 220, 80, 440, 32, calls[game.collector] + "   •   БАТАРЕЯ   +35", 16, gold);
            if (watch < 0 && !atTable)
            {
                int t = Orbit.Near(Me.x, Me.z);
                if (InReach)
                {
                    if (Btn(width - 258, 421, 230, "ЗАБРАТЬ   +35", gold, 65))
                        Act(81);
                }
                else if (t >= 0)
                {
                    if (Btn(width - 258, 421, 230, Orbit.Names[t] + "   ›", teal, 65))
                        atTable = true;
                }
                else
                    Text(mid - 220, 476, 440, 35, "Подойдите к столу или к реактору", 16);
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
            Reveal(mid, watch < 0 ? Me : game.team[watch]);
            if (flash > Time.time)
            {
                float f = (flash - Time.time) / 1.35f;
                int hue = amount < 0 ? pink : teal;
                for (int i = 0; i < 20; i++)
                {
                    float a = i * 2.4f;
                    float r = 35 + 100 * (1 - f);
                    Fill(mid + Mathf.Cos(a) * r, 179 + Mathf.Sin(a) * r * .6f, 4, 8, hue, f);
                }

                Text(mid - 150, 92 + f * 14, 300, 61, (amount > 0 ? "+" : "") + amount, 37, hue);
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
                var v = cam.WorldToScreenPoint(p);
                if (v.z < .35f)
                    return;
                Vector2 a = GUI.matrix.inverse.MultiplyPoint3x4(new Vector3(v.x, Screen.height - v.y, 0));
                if (a.y < 85 || a.y > 475)
                    return;
                Fill(a.x - w / 2, a.y - 14, w, 28, navy, .9f);
                Text(a.x - w / 2, a.y - 14, w, 28, s, 15, color);
            }

            if (game.beacon >= 0)
                Mark(BatteryLocation + Vector3.up, "БАТАРЕЯ +35", gold, 139);
            for (int t = 0; t < 5; t++)
                Mark(new Vector3(Orbit.X[t], 3, Orbit.Z[t] + (t == 4 ? 0 : Orbit.Radius[t] * .76f - .07f)), Orbit.Names[t], t % 2 == 0 ? pink : teal, 138);
            for (int i = 0; i < 6; i++)
                if (actors[i].gameObject.activeSelf)
                    Mark(actors[i].position + Vector3.up * 2.15f, calls[i], colors[i], 96);
        }

        void Board(float m)
        {
            bool viewing = watch >= 0;
            var g = viewing ? game.team[watch] : Me;
            if (g == null)
                return;
            int t = Orbit.Near(g.x, g.z);
            Panel(m - 340, 295, 680, 233, viewing ? gold : teal);
            Text(m - 313, 307, 420, 32, (viewing ? calls[watch] + "    /    " : "") + (t >= 0 ? Orbit.Names[t] : "В ЗАЛЕ"), 19, gold, true);
            if (Btn(m + 188, 304, 138, viewing ? "НАЗАД" : "ОТОЙТИ", tile, 40))
            {
                atTable = false;
                watch = -1;
                return;
            }

            string msg = g.stake > 0 ? "Вы   " + g.cards + " (" + Orbit.Score(g.cards) + ")     Дилер   " + g.dealer + " ?     " + Mathf.CeilToInt(g.handTime) + " с" : g.table == t && g.serial > 0 ? g.result + "     " + (g.delta > 0 ? "+" : "") + g.delta : "";
            if (t == 4)
                msg = game.charge > 0 ? "Зарядка   " + Mathf.CeilToInt(game.charge) + " с" : "Соберите энергию для банка";
            Text(m - 313, 347, 626, 44, msg, 22);
            if (viewing || t < 0)
                return;
            if (g.wait > 0)
            {
                Text(m - 280, 423, 560, 51, "Расчёт…", 16, muted);
                return;
            }

            if (g.stake > 0)
            {
                if (t != 1)
                {
                    Text(m - 275, 409, 550, 45, "Закончите раздачу за столом блэкджека");
                    return;
                }

                if (Btn(m - 283, 424, 275, "ЕЩЁ", teal))
                    Act(1);
                if (Btn(m + 8, 424, 275, "ХВАТИТ", gold))
                    Act(2);
                return;
            }

            if (t == 4)
            {
                if (game.charge <= 0 && Btn(m - 170, 435, 340, "ЗАБРАТЬ   +75", teal))
                    Act(0);
                return;
            }

            for (int k = 0; k < 3; k++)
            {
                int v = k == 0 ? 20 : k == 1 ? 50 : 100;
                if (Btn(m - 310 + k * 100, 393, 91, v.ToString(), v == stake ? gold : tile, 42))
                    stake = v;
            }

            if (t == 0)
            {
                if (Btn(m + 21, 393, 64, "−", tile, 42))
                    number = (number + 36) % 37;
                Text(m + 87, 393, 142, 42, "№  " + number, 20);
                if (Btn(m + 235, 393, 75, "+", tile, 42))
                    number = (number + 1) % 37;
            }
            else
                Text(m, 393, 310, 42, t == 1 ? "Туз = 1 или 11  •  21 платит 3:2" : t == 2 ? "Три одинаковых   ×12" : "Семь   ×6", 15, muted);
            if (game.bank < stake)
            {
                Text(m - 300, 452, 600, 46, "Не хватает фишек. Проверьте реактор", 17, pink);
                return;
            }

            if (t == 0 || t == 3)
            {
                if (Btn(m - 310, 451, 200, t == 0 ? "КРАСНОЕ" : "МЕНЬШЕ 7", pink))
                    Act(0);
                if (Btn(m - 100, 451, 200, t == 0 ? "ЧЁРНОЕ" : "БОЛЬШЕ 7"))
                    Act(1);
                if (Btn(m + 110, 451, 200, t == 0 ? "№ " + number + "   ×36" : "РОВНО 7", teal))
                    Act(t == 0 ? number + 2 : 2);
            }
            else if (Btn(m - 310, 451, 620, t == 1 ? "РАЗДАТЬ" : "КРУТИТЬ", teal))
                Act(0);
        }
    }
}
#endif

