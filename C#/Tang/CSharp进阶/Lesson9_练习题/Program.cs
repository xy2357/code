namespace Lesson9_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            DoubleLinkedList<int> dl = new DoubleLinkedList<int>();
            dl.Add(1);
            dl.Add(2);
            dl.Add(3);
            DoubleLinkedNode<int> node = dl.head;
            while (node != null)
            {
                Console.WriteLine(node.value);
                node = node.nextNode;
            }

            dl.Remove(3);
            node = dl.head;
            while (node != null)
            {
                Console.WriteLine(node.value);
                node = node.nextNode;
            }
        }
    }

    class DoubleLinkedNode<T>
    {
        public T value;

        public DoubleLinkedNode<T> nextNode;
        public DoubleLinkedNode<T> prevNode;

        public DoubleLinkedNode(T value)
        {
            this.value = value;
        }
    }

    class DoubleLinkedList<T>
    {
        private int count = 0;
        public int Count
        {
            get
            {
                return count;
            }
        }
        public DoubleLinkedNode<T> head;
        public DoubleLinkedNode<T> last;

        public void Add(T value)
        {
            DoubleLinkedNode<T> node = new DoubleLinkedNode<T>(value);
            if (head == null)
            {
                head = node;
                last = node;
            }
            else
            {
                last.nextNode = node;
                node.prevNode = last;
                last = node;
            }
            ++count;
        }

        public void Remove(T value)
        {
            #region MyRegion
            //if (head == null)
            //{
            //    return;
            //}

            //if (head.value.Equals(value))
            //{
            //    head = head.nextNode;
            //    head.prevNode = null;
            //    --count;
            //    if (head == null)
            //    {
            //        last = null;
            //        count = 0;
            //    }
            //}

            //if (last.value.Equals(value))
            //{
            //    last = last.prevNode;
            //    last.nextNode = null;
            //    --count;
            //    if (last == null)
            //    {
            //        head = null;
            //        count = 0;
            //    }
            //}

            //DoubleLinkedNode<T> node = head;
            //while (node.nextNode != null)
            //{
            //    if (node.nextNode.value.Equals(value))
            //    {
            //        node.nextNode.nextNode.prevNode = node;
            //        node.nextNode = node.nextNode.nextNode;
            //        --count;
            //        break;
            //    }
            //    node = node.nextNode;
            //}
            #endregion

            DoubleLinkedNode<T> curr = head;

            while (curr != null)
            {
                if (EqualityComparer<T>.Default.Equals(curr.value,value))
                {
                    if (curr.prevNode != null)
                    {
                        curr.prevNode.nextNode = curr.nextNode;
                    }
                    else
                    {
                        head = curr.nextNode;
                    }

                    if (curr.nextNode != null)
                    {
                        curr.nextNode.prevNode = curr.prevNode;
                    }
                    else
                    {
                        last = curr.prevNode;
                    }

                    curr.prevNode = null;
                    curr.nextNode = null;

                    --count;
                    return;
                }
                curr = curr.nextNode;
            }

        }

        public void RemoveAt(int index)
        {
            if (index >= count || index < 0)
            {
                Console.WriteLine($"只有{count}个节点，请输入合法位置");
                return;
            }
            int currCount = 0;
            DoubleLinkedNode<T> curr = head;
            while (true)
            {
                if (currCount == index)
                {
                    if (curr.prevNode != null)
                    {
                        curr.prevNode.nextNode = curr.nextNode;
                    }
                    if (curr.nextNode != null)
                    {
                        curr.nextNode.prevNode = curr.prevNode;
                    }
                    if (index == 0)
                    {
                        head = head.nextNode;
                    }
                    if (index == count - 1)
                    {
                        last = last.prevNode;
                    }

                    curr.prevNode = null;
                    curr.nextNode = null;

                    --count;
                    break;
                }
                curr = curr.nextNode;
                ++currCount;
            }
        }
    }
}
