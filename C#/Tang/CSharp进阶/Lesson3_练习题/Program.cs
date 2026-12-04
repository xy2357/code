using System.Collections;

namespace Lesson3_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            int updateIndex = 0;
            Queue q = new Queue();
            q.Enqueue("0000");
            q.Enqueue("1111");
            q.Enqueue("2222");
            q.Enqueue("3333");
            q.Enqueue("4444");
            q.Enqueue("5555");
            q.Enqueue("6666");
            q.Enqueue("7777");
            q.Enqueue("8888");
            q.Enqueue("9999");

            while (q.Count > 0)
            {
                if (updateIndex % 100000000 == 0)
                {
                    Console.WriteLine(q.Dequeue());
                }
                ++updateIndex;
            }
        }
    }
}
