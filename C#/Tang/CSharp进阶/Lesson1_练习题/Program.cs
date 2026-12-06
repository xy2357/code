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

            bag.Buy(i1,10);
            bag.Buy(i2,2);
            bag.Show();
            bag.Sell(i1,100);
        }
    }

    class BagMgr
    {
        public int Money { get; set; }
        public ArrayList items = new ArrayList();


        public void Buy(Item item, int num)
        {
            if (num < 0)
            {
                return;
            }

            if (Money < item.Price * num)
            {
                Console.WriteLine("钱不够！");
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                Item bagItem = items[i] as Item;
                if (bagItem.Id == item.Id)
                {
                    bagItem.Num += num;
                    Money -= (item.Price * num);
                    Console.WriteLine("你购买了{0}个{1}，花费{2}，剩余金钱{3}", num, bagItem.Name, item.Price * num, Money);
                    return;
                }
            }
            //首次入包：新建一份独立道具，不污染外部模板
            Item newItem = new Item(item.Name, item.Price, item.Id) { Num = num };
            items.Add(newItem);
            item.Num = num;
            Money -= (item.Price * num);
            Console.WriteLine("你购买了{0}个{1}，花费{2}，剩余金钱{3}", num, newItem.Name, item.Price * num, Money);
        }

        public void Sell(Item item, int num)
        {
            if (num <= 0)
            {
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                Item bagItem = items[i] as Item;

                if (bagItem.Id == item.Id)
                {
                    //确定实际能卖几个：想卖的数量超过了持有数量，就全部卖掉
                    int realSellNum = bagItem.Num >= num ? num : bagItem.Num;
                    if (bagItem.Num < num)
                    {
                        Console.WriteLine("数量不足，全部出售");
                    }

                    int earn = realSellNum * bagItem.Price;
                    bagItem.Num -= realSellNum;
                    Money += earn;

                    if (bagItem.Num == 0)
                    {
                        items.RemoveAt(i);
                    }

                    Console.WriteLine($"你出售了{realSellNum}个{bagItem.Name}，获得{earn}，剩余金钱{Money}");
                    return;
                }
            }
            Console.WriteLine($"背包中没有【{item.Name}】，无法出售！");
        }

        public void Show()
        {
            foreach (Item item in items)
            {
                Console.WriteLine($"{item.Name} (ID:{item.Id}) x {item.Num}");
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
            Num = 0;
        }
    }
}
