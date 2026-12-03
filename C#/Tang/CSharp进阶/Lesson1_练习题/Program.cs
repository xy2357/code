using System.Collections;

namespace Lesson1_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Item i1 = new Item("苹果", 10, 1001);
            Item i2 = new Item("长剑", 100, 1002);
            BagMgr bag = new BagMgr();
            bag.Money = 500;

            bag.Buy(i1);
            bag.Buy(i2);
            bag.Show();
            bag.Sell(i1);
        }
    }

    class BagMgr
    {
        public int Money { get; set; }
        public ArrayList items = new ArrayList();


        public void Buy(Item item)
        {
            if (Money >= item.Price)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if ((items[i] as Item).Id == item.Id)
                    {
                        item.Num += 1;
                        Money -= item.Price;
                        Console.WriteLine("你购买了{0}，剩余金钱{1}", item.Name, Money);
                        return;
                    }
                }
                items.Add(item);
                item.Num = 1;
                Money -= item.Price;
                Console.WriteLine("你购买了{0}，剩余金钱{1}", item.Name, Money);
            }
            else
            {
                Console.WriteLine("金钱不足！");
            }
        }

        public void Sell(Item item)
        {
            items.Remove(item);
            Money += item.Price;
            Console.WriteLine("你售出了{0}，剩余金钱{1}", item.Name, Money);
        }

        public void Show()
        {
            foreach (Item item in items)
            {
                Console.WriteLine(item.Name);
            }
        }
    }

    class Item
    {
        public string Name { get; set; }
        public int Price { get; set; }
        public int Id { get; set; }
        public int Num { get; set; }

        public Item(string name, int price, int id)
        {
            Name = name;
            Price = price;
            Id = id;
        }
    }
}
