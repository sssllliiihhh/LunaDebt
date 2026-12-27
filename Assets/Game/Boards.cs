using System;

namespace Luna
{
    public sealed partial class Orbit
    {
        public const int Keno=14, ColorWheel=15, IceWalk=16, Dragon=17, DrawPoker=18, Mines=19, Baccarat=20;
        public const int Collect=30;
        public static readonly int[] ColorRates={2,3,5,10};
        public static bool IsBoard(int kind)=>kind>=Keno;
        public static int CountBits(int mask)
        {
            int count=0;
            while(mask!=0){mask&=mask-1;count++;}
            return count;
        }
        int DrawMask(int cells,int count)
        {
            int mask=0;
            while(count>0)
            {
                int bit=1<<rng.Next(cells);
                if((mask&bit)==0){mask|=bit;count--;}
            }
            return mask;
        }
        public static int BoardRate(int kind,Play p)
        {
            if(kind==IceWalk)return (int)Math.Round(120*Math.Pow(1.29,p.c-1));
            if(kind==Dragon)return (int)Math.Round(100*Math.Pow(3,.25*p.c));
            double chance=1;
            for(int i=0;i<p.c;i++)chance*=(25-p.added-i)/(double)(25-i);
            return p.c==0?100:(int)Math.Min(15000,95/chance);
        }
        public static bool CashBoard(int kind)=>kind==IceWalk || kind==Dragon || kind==Mines;
        void ResolveBoard(Guest g,int rate,string message)
        {
            var p=tables[g.table];
            if(Kind(g.table)!=DrawPoker && Kind(g.table)!=Baccarat)p.cards=message;
            p.dealer=message;
            p.duration=p.age+.74f;
            Pay(g,(int)((long)p.bet*rate/100),message);
        }
        void OpenBoard(Guest g,int kind,int choice)
        {
            var p=tables[g.table];
            p.added=kind==Mines?choice+1:0;
            g.handTime=24;
            if(kind==Mines)p.secret=DrawMask(25,p.added);
            if(kind==DrawPoker)
                for(int i=0;i<4;i++)p.cards+=NewPokerCard(p.cards);
            if(kind==ColorWheel)
            {
                int pick=rng.Next(100);
                p.b=pick<43?0:pick<72?1:pick<91?2:3;
                p.added=choice;
                ResolveBoard(g,p.b==choice?100*ColorRates[p.b]:0,p.b==choice?"Выбранный цвет":"Другой цвет");
                p.duration=2.6f;
            }
            if(kind==Baccarat)
            {
                string player="",house="";
                int Card(bool banker)
                {
                    int rank=rng.Next(1,14);
                    char mark="A23456789TJQK"[rank-1];
                    if(banker)house+=mark;else player+=mark;
                    return Math.Min(10,rank)%10;
                }
                p.added=choice;
                int a=Card(false), b=Card(false), c=Card(true), d=Card(true);
                p.a=(a+b)%10;p.b=(c+d)%10;
                if(Math.Max(p.a,p.b)<8)
                {
                    if(p.a<=5)
                    {
                        p.c=Card(false);p.a=(p.a+p.c)%10;
                        int banker=p.b;
                        if(banker<=2 || banker==3 && p.c!=8 || banker==4 && p.c>=2 && p.c<=7 ||
                           banker==5 && p.c>=4 && p.c<=7 || banker==6 && p.c>=6 && p.c<=7)p.b=(p.b+Card(true))%10;
                    }
                    else if(p.b<=5)p.b=(p.b+Card(true))%10;
                }
                p.cards=player+"/"+house;
                int result=p.a==p.b?2:p.a>p.b?0:1;
                ResolveBoard(g,choice==result?(choice==2?900:choice==0?200:195):result==2?100:0,
                    "Игрок "+p.a+"   •   Банкир "+p.b);
                p.duration=1.8f;
            }
        }
        char NewPokerCard(string used)
        {
            char card;
            do card=(char)('A'+rng.Next(52));while(used.IndexOf(card)>=0);
            return card;
        }
        void BoardAction(Guest g,int kind,int choice)
        {
            Play p=tables[g.table];
            if(kind==Keno)
            {
                if(choice==Collect && p.a!=0)
                {
                    p.b=DrawMask(20,7);p.c=CountBits(p.a&p.b);
                    int picks=CountBits(p.a);
                    int[][] rates={new[]{0,260},new[]{0,90,420},new[]{0,35,165,720},
                        new[]{0,0,100,370,1150},new[]{0,0,65,225,700,2000}};
                    ResolveBoard(g,rates[picks-1][p.c],"Совпадений  "+p.c+" / "+picks);
                }
                else if(choice>=0 && choice<20 && ((p.a&(1<<choice))!=0 || CountBits(p.a)<5))p.a^=1<<choice;
                else return;
            }
            else if(kind==DrawPoker)
            {
                if(choice==Collect)
                {
                    string used=p.cards, result="";
                    for(int i=0;i<4;i++)
                    {
                        char card=(p.a&(1<<i))!=0?p.cards[i]:NewPokerCard(used);
                        used+=card;result+=card;
                    }
                    p.cards=result;
                    int pairs=0, max=0, ranks=0;
                    var count=new int[13];
                    int suit=(result[0]-'A')/13;
                    bool flush=true;
                    foreach(char card in result)
                    {
                        int code=card-'A',rank=code%13;
                        max=Math.Max(max,++count[rank]);
                        ranks|=1<<rank;
                        flush&=code/13==suit;
                    }
                    foreach(int n in count)if(n==2)pairs++;
                    bool straight=false;
                    for(int k=0;k<10;k++)straight|=ranks==(15<<k);
                    straight|=ranks==((7<<10)|1);
                    int rate=max==4?2600:flush&&straight?1800:max==3?470:flush?350:straight?290:pairs==2?250:pairs==1?195:0;
                    ResolveBoard(g,rate,rate==0?"Без пары":max==4?"Каре":max==3?"Тройка":flush?"Флеш":straight?"Стрит":pairs==2?"Две пары":"Пара");
                }
                else if(choice>=0 && choice<4)p.a^=1<<choice;
                else return;
            }
            else if(CashBoard(kind))
            {
                if(choice==Collect && p.c>0){ResolveBoard(g,BoardRate(kind,p),"Выигрыш забран");return;}
                if(kind==IceWalk && choice==0)
                {
                    if(rng.Next(100)<(p.c==0?79:76)){p.c++;p.a=p.c;}
                    else {ResolveBoard(g,0,"Лёд проломился");return;}
                }
                else if(kind==Dragon && choice>=0 && choice<3)
                {
                    p.a|=1<<(3*p.c+choice);
                    if(rng.Next(3)==choice){p.b=1<<(3*p.c+choice);ResolveBoard(g,0,"Глаз дракона");return;}
                    p.c++;
                }
                else if(kind==Mines && choice>=0 && choice<25 && (p.a&(1<<choice))==0)
                {
                    p.a|=1<<choice;
                    if((p.secret&(1<<choice))!=0){p.b=p.secret;ResolveBoard(g,0,"Мина");return;}
                    p.c++;
                }
                else return;
                if((kind==Dragon && p.c==4) || (kind==IceWalk && p.c==8) || (kind==Mines && p.c==25-p.added))
                    ResolveBoard(g,BoardRate(kind,p),"Поле пройдено");
            }
            g.handTime=24;
        }
        bool IsStreetDice(Guest g)=>Kind(g.table)==3 && tables[g.table].added==4;
        void RollStreetDice(Guest g)
        {
            var p=tables[g.table];
            p.a=rng.Next(1,7);p.b=rng.Next(1,7);
            int sum=p.a+p.b;
            int rate=-1;
            if(p.c==0)
            {
                if(sum==7 || sum==11)rate=200;
                else if(sum==2 || sum==3)rate=0;
                else if(sum==12)rate=100;
                else {p.c=sum;p.secret=3;}
            }
            else if(sum==p.c)rate=200;
            else if(--p.secret==0)rate=sum==7?0:100;
            p.age=0;p.duration=1.56f;
            p.cards=rate<0?"Цель "+p.c+"   •   Осталось "+p.secret:sum+"   •   "+(rate==200?"Победа":rate==100?"Возврат":"Проигрыш");
            if(rate>=0)Pay(g,p.bet*rate/100,p.cards);
            else g.handTime=18;
        }
        void CloseBoard(Guest g)
        {
            var p=tables[g.table];
            int kind=Kind(g.table);
            ResolveBoard(g,CashBoard(kind) && p.c>0?BoardRate(kind,p):0,"Раунд завершён");
        }
    }
}
