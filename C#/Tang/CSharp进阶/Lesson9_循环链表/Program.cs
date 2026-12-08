namespace Lesson9_循环链表
{
    internal class Program
    {
        static void Main(string[] args)
        {
            CircularLinkedList<int> cl = new CircularLinkedList<int>();
            cl.Add(1);
            cl.Add(2);
            cl.Add(3);
            Console.WriteLine(cl.head.Value);
            Console.WriteLine(cl.head.nextNode.Value);
            Console.WriteLine(cl.head.nextNode.nextNode.Value);
            Console.WriteLine(cl.head.nextNode.nextNode.nextNode.Value);
            Console.WriteLine(cl.head.nextNode.nextNode.nextNode.nextNode.Value);

            cl.Remove(2);
            Console.WriteLine(cl.head.Value);
            Console.WriteLine(cl.head.nextNode.Value);
            Console.WriteLine(cl.head.nextNode.nextNode.Value);
            Console.WriteLine(cl.head.nextNode.nextNode.nextNode.Value);
            Console.WriteLine(cl.head.nextNode.nextNode.nextNode.nextNode.Value);
        }
    }

    class CircularLinkedNode<T>
    {
        public T? Value { get; set; }
        public CircularLinkedNode<T> prevNode;
        public CircularLinkedNode<T> nextNode;

        public CircularLinkedNode(T value)
        {
            Value = value;
        }
    }

    class CircularLinkedList<T>
    {
        private int count = 0;
        public int Count
        {
            get
            {
                return count;
            }
        }

        public CircularLinkedNode<T> head;
        public CircularLinkedNode<T> tail;
        

        public void Add(T value)
        {
            CircularLinkedNode<T> node = new CircularLinkedNode<T>(value);
            if (head == null)
            {
                head = node;
                tail = node;
                head.nextNode = tail;
                tail.prevNode = head;
            }
            else
            {
                tail.nextNode = node;
                head.prevNode = node;
                node.prevNode = tail;
                node.nextNode = head;
                tail = node;
            }
            ++count;
        }

        public void Remove(T value)
        {
            CircularLinkedNode<T> curr = head;

            for (int i = 0; i < count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(curr.Value, value))
                {
                    if (count == 1)
                    {
                        head = null;
                        tail = null;
                    }
                    else
                    {
                        if (curr == head)
                        {
                            head = head.nextNode;
                        }
                        if (curr == tail)
                        {
                            tail = tail.prevNode;
                        }
                        curr.prevNode.nextNode = curr.nextNode;
                        curr.nextNode.prevNode = curr.prevNode;
                    }

                    curr.nextNode = null;
                    curr.prevNode = null;
                    --count;
                    return;
                }

                curr = curr.nextNode;
            }
        }
    }
}
