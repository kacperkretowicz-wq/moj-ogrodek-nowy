using System;
using System.Collections.Generic;

// Potwierdzenie już zaksięgowanej nagrody, bez referencji do zmienianej książki i bez metod wypłaty.
public sealed class GardenStoryClaimReceipt
{
    public readonly string chapterId,title;
    public readonly int coins,wisdom,dew;
    public GardenStoryClaimReceipt(string chapterId,string title,int coins,int wisdom,int dew)
    {this.chapterId=chapterId??"";this.title=title??"";this.coins=Math.Max(0,coins);this.wisdom=Math.Max(0,wisdom);this.dew=Math.Max(0,dew);}
}

namespace Ember.Mapa
{
    // Kopia wyniku. Zmiany LastProgression lub katalogu po zdarzeniu nie zmieniają pokazu.
    public sealed class MapaNagrodaDane
    {
        public readonly string RozdzialId,Tytul;
        public readonly int OdStopnia,Stopien,Monety,Madrosc,Rosa;
        // Numer prezentu dnia (GardenDailyGiftReceipt.number); 0 — nie prezent.
        public readonly int PrezentNr;
        readonly string[] gatunki,nasiona;
        public bool Rozdzial => !string.IsNullOrEmpty(RozdzialId);
        public bool Prezent => PrezentNr>0;
        public bool Awans => Stopien>OdStopnia;
        public int Gatunki => gatunki.Length;
        public int Nasiona => nasiona.Length;
        public string Gatunek(int i)=>i>=0&&i<gatunki.Length?gatunki[i]:null;
        public string Nasiono(int i)=>i>=0&&i<nasiona.Length?nasiona[i]:null;
        public readonly string Klucz;

        MapaNagrodaDane(string id,string title,int from,int level,int coins,int wisdom,int dew,string[] species,string[] seeds,int gift=0)
        {
            RozdzialId=id??"";Tytul=title??"";OdStopnia=from;Stopien=level;Monety=coins;Madrosc=wisdom;Rosa=dew;PrezentNr=Math.Max(0,gift);
            gatunki=species==null?Array.Empty<string>():(string[])species.Clone();
            nasiona=seeds==null?Array.Empty<string>():(string[])seeds.Clone();
            Klucz=Rozdzial?"rozdzial:"+RozdzialId:Prezent?"prezent:"+PrezentNr:"postep:"+from+":"+level+":"+coins+":"+string.Join(",",gatunki)+":"+string.Join(",",nasiona);
        }
        // Prezent dnia ma własną kartę (tytuł i powitanie), więc nie łączy się z pokazem postępu.
        public static MapaNagrodaDane PrezentDnia(GardenDailyGiftReceipt gift)
        {
            if(gift==null||gift.number<=0)return null;
            var seeds=new string[string.IsNullOrEmpty(gift.species)?0:gift.seeds];for(int i=0;i<seeds.Length;i++)seeds[i]=gift.species;
            return new MapaNagrodaDane(null,null,0,0,gift.coins,0,0,null,seeds,gift.number);
        }
        public static MapaNagrodaDane Postep(GardenProgressionChange change)
        {
            if(change==null||!change.LeveledUp&&!(change.species?.Length>0)&&!(change.giftSpecies?.Length>0))return null;
            return new MapaNagrodaDane(null,null,change.fromLevel,change.level,change.coins,0,0,change.species,change.giftSpecies);
        }
        public static MapaNagrodaDane Kronika(GardenStoryClaimReceipt claim)=>claim==null?null:
            new MapaNagrodaDane(claim.chapterId,claim.title,0,0,claim.coins,claim.wisdom,claim.dew,null,null);
        static int Suma(int a,int b)=>(int)Math.Min(int.MaxValue,(long)a+b);
        public static MapaNagrodaDane Polacz(MapaNagrodaDane a,MapaNagrodaDane b)
        {
            if(a==null)return b;if(b==null)return a;
            if(a.Rozdzial||b.Rozdzial||a.Prezent||b.Prezent)throw new ArgumentException("Rozdziały i prezenty dnia zachowują osobne karty.");
            var species=new List<string>(a.gatunki);foreach(string id in b.gatunki)if(!species.Contains(id))species.Add(id);
            var seeds=new string[a.nasiona.Length+b.nasiona.Length];Array.Copy(a.nasiona,seeds,a.nasiona.Length);Array.Copy(b.nasiona,0,seeds,a.nasiona.Length,b.nasiona.Length);
            return new MapaNagrodaDane(null,null,Math.Min(a.OdStopnia,b.OdStopnia),Math.Max(a.Stopien,b.Stopien),Suma(a.Monety,b.Monety),0,0,species.ToArray(),seeds);
        }
    }

    // 14 rozdziałów + jeden połączony pokaz postępu mieści się w stałej kolejce 16 miejsc.
    // Przepełnienie może pominąć tylko pokaz: pieniądze/nasiona nigdy nie należą do tej kolejki.
    public sealed class MapaKolejkaNagrod
    {
        public const int Pojemnosc=16;
        const int Zapamietane=64;
        readonly MapaNagrodaDane[] kolejka=new MapaNagrodaDane[Pojemnosc];
        readonly string[] klucze=new string[Zapamietane];
        int nastepnyKlucz;
        public int Liczba {get;private set;}
        public int Pominiete {get;private set;}
        public bool Dodaj(MapaNagrodaDane dane)
        {
            if(dane==null)return false;
            for(int i=0;i<klucze.Length;i++)if(klucze[i]==dane.Klucz)return false;
            klucze[nastepnyKlucz++%Zapamietane]=dane.Klucz;
            if(!dane.Rozdzial&&!dane.Prezent)
                for(int i=0;i<Liczba;i++)if(!kolejka[i].Rozdzial&&!kolejka[i].Prezent){kolejka[i]=MapaNagrodaDane.Polacz(kolejka[i],dane);return true;}
            if(Liczba==Pojemnosc){Pominiete++;return false;}
            int indeks=Liczba;
            if(dane.Rozdzial){indeks=0;while(indeks<Liczba&&kolejka[indeks].Rozdzial)indeks++;}
            for(int i=Liczba;i>indeks;i--)kolejka[i]=kolejka[i-1];
            kolejka[indeks]=dane;Liczba++;return true;
        }
        public MapaNagrodaDane Wez()
        {
            if(Liczba==0)return null;var dane=kolejka[0];
            for(int i=1;i<Liczba;i++)kolejka[i-1]=kolejka[i];kolejka[--Liczba]=null;return dane;
        }
        public void Wyczysc(){Array.Clear(kolejka,0,kolejka.Length);Array.Clear(klucze,0,klucze.Length);Liczba=0;nastepnyKlucz=0;Pominiete=0;}
    }
}
