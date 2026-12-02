namespace 第五关_多态
{
    interface IUse
    {
        void Trigger();
    }

    abstract class Item
    {
        public abstract void PickUp();
    }

    class Bomb : Item, IUse
    {
        public override void PickUp()
        {
            throw new NotImplementedException();
        }

        void IUse.Trigger()
        {
            throw new NotImplementedException();
        }
    }
    internal class Program
    {
        static void Main(string[] args)
        {
            Item it = new Bomb();
            it.PickUp();
            (it as IUse).Trigger();
        }
    }

    class Father
    {
        public virtual void Speak()
        {
            Console.WriteLine("我是爸爸");
        }
    }

    class Son : Father
    {
        public override void Speak()
        {
            Console.WriteLine("我是儿子");
        }
    }

    class A
    {
        public virtual void F1() => Console.WriteLine("A1");
        public virtual void F2() => Console.WriteLine("A2");
    }

    class B : A
    {
        public override void F1() => Console.WriteLine("B1");
        public new void F2() => Console.WriteLine("B2");
    }
}
