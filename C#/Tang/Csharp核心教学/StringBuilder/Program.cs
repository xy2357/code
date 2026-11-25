using System.Text;

namespace StringBuilder相关
{
    internal class Program
    {
        static void Main(string[] args)
        {
            StringBuilder str = new StringBuilder("123123123", 100);
            Console.WriteLine(str);
            str.Append("444");
            Console.WriteLine(str);
            str.Insert(1, "555");
            Console.WriteLine(str);
            str.Remove(0, 5);
            Console.WriteLine(str);
        }
    }
}
