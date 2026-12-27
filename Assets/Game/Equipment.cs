using System;

namespace Luna
{
    public sealed partial class Orbit
    {
        public const int Relief=8, Beacon=9, Tonic=10, Camera=11, Concert=12, Dividend=13,
            GamblePrize=14, GoldChip=15, Overclock=16, Mystery=17, Amplifier=18;

        static readonly int[] WardrobeCost={2,3,4};
        public const int WardrobePieces=21;
        public static int ClothingPrice(int piece)=>WardrobeCost[piece%3];
        public static int TryOn(int outfit,int piece)
        {
            if(piece<0 || piece>=WardrobePieces)return outfit;
            int shift=2*(piece/3);
            return (outfit&~(3<<shift)) | ((piece%3+1)<<shift);
        }
        public static bool OutfitVisible(int outfit,int dye,int part)
        {
            bool hat=(outfit&3)!=0;
            if(part>=28)return hat && ((outfit>>2)&3)==part-27;
            if(part>=21)return dye==part-20;
            if(part>=3 && part<6 && hat)return false;
            return ((outfit>>(2*(part/3)))&3)==part%3+1;
        }
        public bool CanDress(Guest g)=>phase==1 && route==Stop.Home && !g.seated && AtShop(g);

        void RestoreClothes(Guest g,int unlocked)
        {
            // Cosmetic preferences belong to the player's device and never affect stakes or payouts.
            if(g.clothesLoaded)return;
            g.clothesLoaded=true;
            g.clothesOwned=unlocked&((1<<WardrobePieces)-1);
        }

        void RestoreOutfit(Guest g,int selected)
        {
            if(!g.clothesLoaded || g.styleLoaded)return;
            g.styleLoaded=true;
            for(int cat=0;cat<7;cat++)
            {
                int style=(selected>>(cat*2))&3;
                if(style>0 && (g.clothesOwned&(1<<(cat*3+style-1)))!=0)
                    g.outfit|=style<<(cat*2);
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
            int shift=(piece/3)*2,style=piece%3+1;
            int current=(g.outfit>>shift)&3;
            g.outfit=current==style?g.outfit&~(3<<shift):TryOn(g.outfit,piece);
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
