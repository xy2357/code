namespace Lesson11_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Mom mom = new Mom();
            Dad dad = new Dad();
            Son son = new Son();
            mom.onEat += mom.Eat;
            mom.onEat += dad.Eat;
            mom.onEat += son.Eat;
            mom.Cooking();
        }
    }

    abstract class FamilyMember
    {
        public abstract void Eat();
    }

    class Mom : FamilyMember
    {
        public Action onEat = null;

        public void Cooking()
        {
            Console.WriteLine("妈妈正在做饭");
            Console.WriteLine("妈妈饭做好了");
            Console.WriteLine("开饭了");
            onEat.Invoke();
        }
        public override void Eat()
        {
            Console.WriteLine("妈妈吃饭");
        }
    }

    class Dad : FamilyMember
    {
        public override void Eat()
        {
            Console.WriteLine("爸爸吃饭");
        }
    }

    class Son : FamilyMember
    {
        public override void Eat()
        {
            Console.WriteLine("儿子吃饭");
        }
    }
}
