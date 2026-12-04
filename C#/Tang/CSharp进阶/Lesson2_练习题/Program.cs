using System.Collections;

namespace Lesson2_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            CalBin(57);
            Console.WriteLine();
            CalBin(11);
        }

        static void CalBin(int num)
        {
            Stack stack = new Stack();
            do
            {
                stack.Push(num % 2);
                num = num / 2;
            } while (num > 0);

            while (stack.Count > 0)
            {
                Console.Write(stack.Pop());
            }
        }
    }
}
