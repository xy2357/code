namespace Lesson15_练习题3
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Dictionary<int, int> d = new Dictionary<int, int>();
            d.Add(6, 6);
            d.Add(1, 1);
            d.Add(3, 3);
            d.Add(8, 8);
            d.Add(2, 2);
            d.Add(9, 9);
            d.Add(4, 4);
            d.Add(5, 5);
            d.Add(7, 7);

            List<KeyValue> list = GetList(d);
            //list.Sort((a, b) => a.Key.CompareTo(b.Key));
            list.Sort((a, b) => a.Value.CompareTo(b.Value));

            foreach (var item in list)
            {
                Console.WriteLine(item.Value);
            }
        }

        static List<KeyValue> GetList(Dictionary<int, int> dic)
        {
            List<KeyValue> dicList = new List<KeyValue>();
            foreach (var item in dic)
            {
                KeyValue keyValue = new KeyValue();
                keyValue.Key = item.Key;
                keyValue.Value = item.Value;
                dicList.Add(keyValue);
            }
            return dicList;
        }
    }

    class KeyValue
    {
        public int Key { get; set; }
        public int Value { get; set; }
    }
}
