namespace Lesson13_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine(Fun1(2)(3));
        }

        static Func<int,int> Fun1(int a)
        {
            return delegate (int b)
                {
                    return a * b;
                };
        }
    }
}
