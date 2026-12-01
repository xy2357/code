namespace 第三关_索引器_拓展方法
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Bag bag = new Bag();
            bag[0] = "食物";
            bag[1] = "武器";
            bag[2] = "衣服";
            bag.PrintAll(3);
        }
    }

    class Bag
    {
        private string[] items = new string[3];

        public string this[int index]
        {
            get
            {
                if (index < 0 || index >= items.Length)
                {
                    return "空";
                }
                return items[index];
            }
            set
            {
                if (index >= 0 && index < items.Length)
                {
                    items[index] = value;
                }
            }
        }
    }

    static class BagExt
    {
        public static void PrintAll(this Bag bag, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Console.WriteLine(bag[i]);
            }
        }
    }
}
