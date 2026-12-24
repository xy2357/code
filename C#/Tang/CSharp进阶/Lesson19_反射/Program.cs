using Lesson19_反射类库;
using System.Reflection;

namespace Lesson19_反射
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Assembly assembly = Assembly.LoadFrom(@"F:\code\code\C#\Tang\CSharp进阶\Lesson19_反射类库\bin\Debug\net8.0\Lesson19_反射类库.dll");
            Type[] types = assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                Console.WriteLine(types[i]);
            }

            Type player = assembly.GetType("Lesson19_反射类库.Player");
            //MemberInfo[] members = player.GetMembers();
            //for (int i = 0; i < members.Length; i++)
            //{
            //    Console.WriteLine(members[i]);
            //}

            ConstructorInfo[] constructors = player.GetConstructors();
            for (int i = 0; i < constructors.Length; i++)
            {
                Console.WriteLine(constructors[i]);
            }
            //Console.WriteLine(constructors[0]);
            ParameterInfo[] parameters = constructors[0].GetParameters();
            for (int i = 0; i < parameters.Length; i++)
            {
                Console.WriteLine(parameters[i]);
            }
            Type type3 = parameters[2].ParameterType;

            FieldInfo[] fields = type3.GetFields();
            for (int i = 0; i < fields.Length; i++)
            {
                Console.WriteLine(fields[i].Name);
                Console.WriteLine(fields[i].FieldType);
            }

            object pos = Activator.CreateInstance(type3);

            FieldInfo x = type3.GetField("posX");
            FieldInfo y = type3.GetField("posY");
            x.SetValue(pos, 3);
            y.SetValue(pos, 5);

            Player obj = Activator.CreateInstance(player, "小明", 100, pos) as Player;
            Console.WriteLine(obj.Name);
            Console.WriteLine(obj.Hp);
            Console.WriteLine(obj.Pos.posX);
            Console.WriteLine(obj.Pos.posY);
        }
    }
}
