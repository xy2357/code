using System.Collections;

namespace Lesson21_迭代器
{
    internal class Program
    {
        static void Main(string[] args)
        {
            MyClass1 myClass1 = new MyClass1();

            foreach (var item in myClass1)
            {
                Console.WriteLine(item);
            }
        }
    }

    class MyClass1 : IEnumerator,IEnumerable
    {
        public int[] list;

        private int index = -1;

        public MyClass1()
        {
            list = new int[]{ 1,2,3,4,5,6,7,8};
        }

        public object Current => list[index];

        public IEnumerator GetEnumerator()
        {
            this.Reset();
            return this;
        }

        public bool MoveNext()
        {
            ++index;
            return index < list.Length;
        }

        public void Reset()
        {
            index = -1;
        }
    }
}
