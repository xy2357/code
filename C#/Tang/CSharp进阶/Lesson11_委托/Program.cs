namespace Lesson11_委托
{
    internal class Program
    {
        static void Main(string[] args)
        {
            DelegateTest t = new DelegateTest();

            MyDelegate myDelegate = null;
            myDelegate += t.MyFun1;
            myDelegate += t.MyFun2;
            myDelegate += t.MyFun3;
            myDelegate.Invoke();

            MyDelegate myDelegate2 = t.MyFun2;
            MyDelegate myDelegate3 = t.MyFun3;
            t.Add(myDelegate2, myDelegate3);
            t.myDelegate1();
            t.myDelegate2();

            Action action1 = null;
            Func<int> func = null;

            Action<int> action2 = new Action<int>(t.MyFun4);
        }
    }

    public delegate void MyDelegate();

    class DelegateTest
    {
        public MyDelegate myDelegate1;
        public MyDelegate myDelegate2;

        public void MyFun1()
        {
            Console.WriteLine("我是方法1");
        }

        public void MyFun2()
        {
            Console.WriteLine("我是方法2");
        }

        public void MyFun3()
        {
            Console.WriteLine("我是方法3");
        }

        public void MyFun4(int i)
        {
            Console.WriteLine("我是方法4");
        }

        public void Add(MyDelegate myFun, MyDelegate myFun2)
        {
            this.myDelegate1 = myFun;
            this.myDelegate2 = myFun2;
        }
    }
}
