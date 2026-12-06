namespace Lesson6_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            ArrayList<int> array = new ArrayList<int>();
            Console.WriteLine(array.Count);
            Console.WriteLine(array.Capacity);
            array.Add(1);
            array.Add(2);
            array.Add(3);
            Console.WriteLine(array.Count);
            Console.WriteLine(array.Capacity);
        }
    }

    class Mgr<T> where T : class, new()
    {
        private static T instance = new T();

        protected Mgr() { }

        public static T Instance
        {
            get
            {
                return instance;
            }
        }
    }

    class ArrayList<T>
    {
        private T[] array;
        //实际的长度
        private int count;
        public ArrayList()
        {
            //初始长度为0
            count = 0;
            //初始的容量
            array = new T[8];
        }
        public int Capacity 
        { 
            get
            {
                return array.Length;
            }
        }
        public int Count 
        {
            get
            {
                return count;
            }
        }
        public T this[int index]
        {
            get
            {
                if (index < 0 || index >= Count)
                {
                    Console.WriteLine("索引不合法");
                    return default;
                }
                return array[index];
            }
            set
            {
                if (index < 0 || index >= Count)
                {
                    Console.WriteLine("索引不合法");
                    return;
                }
                array[index] = value; 
            }
        }
        public void Add(T value)
        {
            //判断是否需要扩容
            if (count >= Capacity)
            {
                T[] temp = new T[Capacity * 2];
                for (int i = 0; i < Capacity; i++)
                {
                    temp[i] = array[i];
                }
                array = temp;
            }
            //不需要扩容，直接加
            array[count] = value;
            ++count;
        }
        public void Remove(T value)
        {
            int index = -1;
            for (int i = 0; i < Count; i++)
            {
                if (array[i].Equals(value))
                {
                    index = i;
                    break;
                }
            }

            if (index != -1)
            {
                RemoveAt(index);
            }
        }
        public void RemoveAt(int index)
        {
            if (index < 0 || index >= Count)
            {
                Console.WriteLine("索引不合法");
                return;
            }

            for (; index < Count - 1; index++)
            {
                array[index] = array[index + 1];
            }
            //最后一个数改为默认值
            array[Count - 1] = default(T);
            --count;
        }
    }
}
