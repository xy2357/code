namespace Lesson15_练习题2
{
    enum E_Type
    {
        Weapon = 1,
        Cloth = 2,
        Food = 3,
        Medicien = 4,
    }

    enum E_Quality
    {
        Gold = 1,
        Rare = 2,
        Normal = 3,
    }
    internal class Program
    {
        static void Main(string[] args)
        {
            Item item1 = new Item("破衣服", E_Type.Cloth, E_Quality.Normal);
            Item item2 = new Item("龙袍", E_Type.Cloth, E_Quality.Gold);
            Item item3 = new Item("铁甲", E_Type.Cloth, E_Quality.Rare);
            Item item4 = new Item("还魂丹", E_Type.Medicien, E_Quality.Gold);
            Item item5 = new Item("治疗药水", E_Type.Medicien, E_Quality.Normal);
            Item item6 = new Item("蓝药", E_Type.Medicien, E_Quality.Rare);
            Item item7 = new Item("包子", E_Type.Food, E_Quality.Normal);
            Item item8 = new Item("汉堡", E_Type.Food, E_Quality.Rare);
            Item item9 = new Item("铁剑", E_Type.Weapon, E_Quality.Normal);
            Item item10 = new Item("屠龙刀", E_Type.Weapon, E_Quality.Gold);

            List<Item> itemList = new List<Item>();
            itemList.Add(item1);
            itemList.Add(item7);
            itemList.Add(item2);
            itemList.Add(item3);
            itemList.Add(item10);
            itemList.Add(item4);
            itemList.Add(item9);
            itemList.Add(item5);
            itemList.Add(item8);
            itemList.Add(item6);

            itemList.Sort((a, b) =>
            {
                //类型不同按类型比较
                if (a.Type != b.Type)
                {
                    return a.Type > b.Type ? 1 : -1;
                }
                //按品质比较
                else if (a.Quality != b.Quality)
                {
                    return a.Quality > b.Quality ? 1 : -1;
                }
                //否则直接按名字长度比
                else
                {
                    return a.Name.Length > b.Name.Length ? 1 : -1;
                }
            });

            itemList.Sort((a, b) => a.Name.Length.CompareTo(b.Name.Length));
            itemList.Sort((a, b) => a.Quality.CompareTo(b.Quality));
            itemList.Sort((a, b) => a.Type.CompareTo(b.Type));

            foreach (var item in itemList)
            {
                Console.WriteLine(item.Name);
            }
        }
    }

    class Item
    {
        public string? Name { get; set; }
        public E_Type Type { get; set; }
        public E_Quality Quality { get; set; }

        public Item(string name,E_Type type,E_Quality quality)
        {
            Name = name;
            Type = type;
            Quality = quality;
        }

    }
}
