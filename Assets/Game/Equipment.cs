using System;

namespace Luna
{
    public sealed partial class Orbit
    {
        public const int Relief=8, Beacon=9, Tonic=10, Camera=11, Concert=12, Dividend=13,
            GamblePrize=14, GoldChip=15, Overclock=16, Mystery=17, Amplifier=18;

        // Keep the original 21 purchase bits, seven pairs of style bits and dye at bits 14–16.
        // Each category gets a third style bit above the dye for the new cuts.
        public const int WardrobePieces=30, SuitCategory=5, CompactHair=WardrobePieces+7;
        public const int WardrobeMask=(1<<WardrobePieces)-1;
        public static int ClothingCategory(int piece)=>piece<21?piece/3:piece<28?piece-21:SuitCategory;
        public static int ClothingStyle(int piece)=>piece<21?piece%3+1:piece<28?4:piece-23;
        public static int ClothingId(int category,int style)=>style<=3?category*3+style-1:style==4?21+category:23+style;
        public static int ClothingPrice(int piece)=>Math.Min(4,ClothingStyle(piece)+1);
        public static int StyleMask(int category)=>(3<<(category*2))|(1<<(17+category));
        public static int WornStyle(int outfit,int category)=>
            ((outfit>>(category*2))&3)|(((outfit>>(17+category))&1)<<2);

        public static int TryOn(int outfit,int piece)
        {
            if(piece<0 || piece>=WardrobePieces)return outfit;
            int cat=ClothingCategory(piece),style=ClothingStyle(piece);
            return (outfit&~StyleMask(cat))|((style&3)<<(cat*2))|((style>>2)<<(17+cat));
        }
        public static bool OutfitVisible(int outfit,int dye,int part)
        {
            bool hat=WornStyle(outfit,0)!=0;
            if(part>=CompactHair)return hat && WornStyle(outfit,1)==part-CompactHair+1;
            if(part>=WardrobePieces)return dye==part-WardrobePieces+1;
            int cat=ClothingCategory(part);
            return !(cat==1 && hat) && WornStyle(outfit,cat)==ClothingStyle(part);
        }
        public bool CanDress(Guest g)=>phase==1 && route==Stop.Home && !g.seated && AtShop(g);

        void RestoreClothes(Guest g,int unlocked)
        {
            // Cosmetic preferences belong to the player's device and never affect stakes or payouts.
            if(g.clothesLoaded)return;
            g.clothesLoaded=true;
            g.clothesOwned|=unlocked&WardrobeMask;
        }

        void RestoreOutfit(Guest g,int selected)
        {
            if(!g.clothesLoaded || g.styleLoaded)return;
            g.styleLoaded=true;
            for(int cat=0;cat<7;cat++)
            {
                int style=WornStyle(selected,cat);
                if(style==0 || style>(cat==SuitCategory?6:4))continue;
                int piece=ClothingId(cat,style);
                if((g.clothesOwned&(1<<piece))!=0)g.outfit=TryOn(g.outfit,piece);
            }
            g.dye=(selected>>14)&7;
        }

        void Wear(Guest g,int piece)
        {
            if(!CanDress(g) || !g.clothesLoaded)return;
            int bit=1<<piece,price=ClothingPrice(piece);
            if((g.clothesOwned&bit)==0)
            {
                if(tickets<price)return;
                tickets-=price;
                g.clothesOwned|=bit;
            }
            int cat=ClothingCategory(piece);
            g.outfit=WornStyle(g.outfit,cat)==ClothingStyle(piece)?g.outfit&~StyleMask(cat):TryOn(g.outfit,piece);
        }

        static bool Nearby(Guest a,Guest b)
        {
            float x=a.x-b.x,z=a.z-b.z;
            return x*x+z*z<=16;
        }

        bool InAura(Guest g,int item)
        {
            foreach(var other in team)
                if(other!=null && other.Owns(item) && Nearby(g,other))return true;
            return false;
        }

        bool ApplyEquipment(Guest g,int item)
        {
            if(item==Camera)
            {
                Guest subject=null;
                for(int i=0;i<team.Length;i++)
                    if(team[i]!=null && team[i]!=g && team[i].winChain>=2 && Nearby(g,team[i]) &&
                        (subject==null || team[i].winChain>subject.winChain))subject=team[i];
                if(subject==null)return false;
                subject.photoBuff=24;
            }
            else if(item==GamblePrize)
            {
                int prize=g.lastPrize;
                if(prize<=0 || bank<prize)return false;
                g.lastPrize=0;
                int change=(rng.Next(3)==0?2:-1)*prize;
                bank+=change;
                g.delta=change;
            }
            else if(item==Mystery)
            {
                int count=0,found=-1;
                for(int i=0;i<Goods.Length;i++)
                {
                    if(i==Mystery || i==Rewind || g.Packed(i) || g.Owns(i))continue;
                    if(rng.Next(++count)==0)found=i;
                }
                if(found<0)return false;
                g.inventory|=1<<found;
            }
            else
            {
                g.perks|=1<<item;
                if(item==Beacon)g.beaconBuff=18;
                if(item==Concert)g.concertBuff=24;
                if(item==Tonic)g.tonicBuff=24;
            }
            return true;
        }

        int BonusProfit(Guest g,int profit)
        {
            int rate=0;
            if(g.Owns(Profit))rate+=20;
            if(g.Owns(Tonic))rate+=35;
            if(g.photoBuff>0)rate+=25;
            if(InAura(g,Concert))rate+=20;
            if(g.Owns(Amplifier) && rate>0)rate+=10;
            return rate==0?0:Math.Max(1,(int)((long)profit*rate/100));
        }
    }
}
