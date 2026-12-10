namespace Lesson14_Lambda
{
    internal class Program
    {
        static void Main(string[] args)
        {
            //ClosureClass c = new ClosureClass();
            //for (int i = 0; i <= 10; i++)
            //{
            //    c.a = i;
            //    c.AnonymousMethod();
            //}

            Console.WriteLine(Func1(2)(3));
        }
        static Func<int,int> Func1(int a)
        {
            return (b) => { return a * b; };
        }

    }



    public sealed class ClosureClass
    {

        public int a = 0; // 原来的局部参数 a，变成了堆上对象的字段！

        // 原来的匿名函数，变成了这个类的普通成员方法
        public int AnonymousMethod(int b)
        {
            return a * b;
        }
    }
}
