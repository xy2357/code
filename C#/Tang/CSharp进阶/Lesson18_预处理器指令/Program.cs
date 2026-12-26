#define Unity5

namespace Lesson18_预处理器指令
{
    internal class Program
    {
        static void Main(string[] args)
        {
#if Unity5
global::System.Console.WriteLine("哈哈哈");
#endif
            Console.WriteLine("Hello, World!");
        }
    }
}
