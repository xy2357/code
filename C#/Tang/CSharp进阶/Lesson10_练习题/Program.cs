namespace Lesson10_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            LinkedList<int> linkedList = new LinkedList<int>();
            Random r = new Random();
            linkedList.AddFirst(r.Next(0, 101));
            linkedList.AddFirst(r.Next(0, 101));
            linkedList.AddFirst(r.Next(0, 101));
            linkedList.AddFirst(r.Next(0, 101));
            linkedList.AddFirst(r.Next(0, 101));
            linkedList.AddFirst(r.Next(0, 101));
            linkedList.AddFirst(r.Next(0, 101));
            linkedList.AddFirst(r.Next(0, 101));
            linkedList.AddFirst(r.Next(0, 101));
            linkedList.AddFirst(r.Next(0, 101));

            LinkedListNode<int> currNode = linkedList.First;
            while (currNode != null)
            {
                Console.Write(currNode.Value + " ");
                currNode = currNode.Next;
            }
            Console.WriteLine();
            Console.WriteLine("***********************");
            currNode = linkedList.Last;
            while (currNode != null)
            {
                Console.Write(currNode.Value + " ");
                currNode = currNode.Previous;
            }
        }
    }
}
