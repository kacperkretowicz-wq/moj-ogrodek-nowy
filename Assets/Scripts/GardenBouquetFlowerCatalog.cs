using System;
using System.Collections.Generic;

// Exported from original core/garden/content.js at ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff.
// 21.10.2026: ceny kwiatów gruntowych = productPrice z krzywej cen (Docs/Analiza/krzywa_cen.csv), jak w katalogu gatunków.
// Data only: this catalog does not unlock or grant unimplemented crops.
public static class GardenBouquetFlowerCatalog
{
    public sealed class Flower
    {
        public readonly string id, name;
        public readonly int price;
        public readonly string[] colors;
        public Flower(string id, string name, int price, params string[] colors)
        { this.id=id; this.name=name; this.price=price; this.colors=colors; }
    }
    static readonly Dictionary<string, Flower> Flowers = new Dictionary<string, Flower>(StringComparer.Ordinal)
    {
        { "daisy", new Flower("daisy", "Stokrotka", 4, "white", "pink") },
        { "pansy", new Flower("pansy", "Bratek", 7, "violet", "yellow", "blue", "orange", "bicolor") },
        { "sunflower", new Flower("sunflower", "Słonecznik", 36, "gold", "rust") },
        { "marigold", new Flower("marigold", "Aksamitka", 6, "orange", "gold") },
        { "chamomile", new Flower("chamomile", "Rumianek", 4, "white") },
        { "mint", new Flower("mint", "Mięta Pieprzowa", 6, "green") },
        { "tulip", new Flower("tulip", "Tulipan", 6, "red", "yellow", "pink", "white", "purple") },
        { "daffodil", new Flower("daffodil", "Żonkil", 9, "yellow", "cream") },
        { "lavender", new Flower("lavender", "Lawenda", 21, "violet", "white") },
        { "rose", new Flower("rose", "Róża Angielska", 25, "pink", "red", "tea") },
        { "hydrangea", new Flower("hydrangea", "Hortensja Bukietowa", 34, "pink", "blue") },
        { "peony", new Flower("peony", "Piwonia Chińska", 28, "crimson", "white") },
        { "iris", new Flower("iris", "Irys Syberyjski", 17, "violet", "blue") },
        { "sage", new Flower("sage", "Szałwia Lekarska", 18, "purple") },
        { "zinnia", new Flower("zinnia", "Cynia Wytworna", 13, "scarlet", "magenta") },
        { "dahlia", new Flower("dahlia", "Dalia Kaktusowa", 16, "coral", "burgundy") },
        { "wild_rose", new Flower("wild_rose", "Dzika Róża", 13, "blush_pink") },
        { "bellflower", new Flower("bellflower", "Dzwonek Karpacki", 10, "sky_blue", "white") },
        { "carnation", new Flower("carnation", "Goździk Ogrodowy", 15, "crimson", "salmon") },
        { "orchid", new Flower("orchid", "Storczyk Falenopsis", 30, "magenta", "white") },
        { "vanilla", new Flower("vanilla", "Wanilia Pnąca", 45, "yellow") },
        { "bird_of_paradise", new Flower("bird_of_paradise", "Strelicja Królewska", 65, "orange_blue") },
        { "night_cactus", new Flower("night_cactus", "Królowa Nocy", 120, "white") },
        { "hibiscus", new Flower("hibiscus", "Hibiskus Różany", 24, "crimson", "coral") },
        { "bonsai_ficus", new Flower("bonsai_ficus", "Fikus Bonsai", 80, "green") },
        { "carnivorous_plant", new Flower("carnivorous_plant", "Muchołówka", 38, "red_green") },
        { "lucky_bamboo", new Flower("lucky_bamboo", "Bambus Szczęścia", 35, "emerald") },
        { "eucalyptus", new Flower("eucalyptus", "Eukaliptus Niebieski", 42, "silver_blue") },
        { "aloe", new Flower("aloe", "Aloes Drzewiasty", 30, "glaucous") },
        { "damask_rose", new Flower("damask_rose", "Róża Damasceńska", 150, "pearl") },
        { "moon_fern", new Flower("moon_fern", "Paproć Księżycowa", 200, "emerald") },
        { "blue_magnolia", new Flower("blue_magnolia", "Błękitna Magnolia", 260, "sky_silver") },
        { "crystal_lotus", new Flower("crystal_lotus", "Kryształowy Lotos", 320, "prism") },
        { "star_jasmine", new Flower("star_jasmine", "Gwiezdny Jaśmin", 70, "starlight") },
        { "phoenix_blossom", new Flower("phoenix_blossom", "Kwiat Feniksa", 600, "fire") },
        { "golden_waterlily", new Flower("golden_waterlily", "Złota Lilia Wodna", 380, "gold") },
        { "tree_of_life", new Flower("tree_of_life", "Drzewo Życia Bonsai", 520, "aurora") },
        { "scarlet_amaryllis", new Flower("scarlet_amaryllis", "Szkarłatny Amarylis", 290, "velvet_red") },
        { "sun_rose", new Flower("sun_rose", "Róża Słoneczna", 500, "sun_gold") },
        { "amber_drop", new Flower("amber_drop", "Kropla Bursztynu", 210, "amber") },
        { "sapphire_iris", new Flower("sapphire_iris", "Szafir Północy", 240, "sapphire") },
        { "grandma_orchid", new Flower("grandma_orchid", "Rajska Orchidea Królewska", 280, "pink_cream") },
        { "silver_edelweiss", new Flower("silver_edelweiss", "Srebrzysty Szarotnik", 300, "silver_wool") },
        { "fire_crocus", new Flower("fire_crocus", "Ognisty Krokus", 180, "flame") },
    };
    public static Flower Find(string id) => id != null && Flowers.TryGetValue(id, out var flower) ? flower : null;
    public static string[] Ids() { var ids=new string[Flowers.Count]; Flowers.Keys.CopyTo(ids,0); return ids; }
}
