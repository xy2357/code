namespace Lesson13_匿名函数
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Action a = delegate ()
            {
                Console.WriteLine("哈哈哈");
            };
            a();

            Test(
            delegate ()
            {
                Console.WriteLine("呵呵呵");
            }, 
            delegate ()
            {
                return 5;
            });
        }
        public static void Test(Action Fun1,Func<int> Fun2)
        {
            Fun1();
            Console.WriteLine(Fun2());
        }
    }

    
}
