using System.Collections;

namespace Lesson3_Queue
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Queue q = new Queue();
            Stack s = new Stack();
            q.Enqueue(1);
            q.Enqueue(2);
            q.Enqueue(3);
            s.Push(1);
            s.Push(2);
            s.Push(3);

            Console.WriteLine(q.Dequeue());
            Console.WriteLine(q.Dequeue());
            Console.WriteLine(q.Dequeue());
            Console.WriteLine(s.Pop());
            Console.WriteLine(s.Pop());
            Console.WriteLine(s.Pop());
        }
    }
}
