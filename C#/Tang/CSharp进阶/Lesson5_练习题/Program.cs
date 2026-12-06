namespace Lesson5_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            CheckType(1);
            CheckType('i');
            CheckType(1.2f);
            CheckType("哈哈哈");
            CheckType(1.2);
            object o = 123;
            CheckType(o); 
        }

        public static void CheckType<T>(T t)
        {
            if (typeof(T) == typeof(int))
            {
                Console.WriteLine($"整形，4字节");
            }
            else if (typeof(T) == typeof(char))
            {
                Console.WriteLine($"字符，2字节");
            }
            else if (typeof(T) == typeof(float))
            {
                Console.WriteLine($"单精度浮点数，4字节");
            }
            else if (typeof(T) == typeof(string))
            {
                Console.WriteLine($"字符串");
            }
            else
            {
                Console.WriteLine("其他类型");
            }
        }
    }
}
