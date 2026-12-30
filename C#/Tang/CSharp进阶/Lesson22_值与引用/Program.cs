namespace Lesson22_值与引用
{
    interface ITest
    {
        int Value { get; set; }
    }

    struct TestStruct : ITest
    {
        public int Value { get; set; }
    }

    internal class Program
    {
        static void Main(string[] args)
        {
            TestStruct ts1 = new TestStruct();
            ts1.Value = 10;
            TestStruct ts2 = ts1;
            ts1.Value = 20;
            Console.WriteLine(ts1.Value);
            Console.WriteLine(ts2.Value);

            ITest its1 = ts1;
            ITest its2 = its1;
            its2.Value = 99;
            Console.WriteLine(its1.Value);
            Console.WriteLine(its2.Value);
        }
    }
}
