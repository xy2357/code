using System.Reflection;

namespace Lesson20_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Assembly assembly = Assembly.LoadFrom(@"E:\\code\\C#\\Tang\\CSharp进阶\\Lesson20_特性类库\\bin\\Debug\\net8.0\\Lesson20_特性类库.dll");
            Type[] types = assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                Console.WriteLine(types[i]);
            }

            Type playerType = assembly.GetType("Lesson20_特性类库.Player");

            object playerObj = Activator.CreateInstance(playerType);
            Console.WriteLine(playerObj);

            FieldInfo[] fields = playerType.GetFields();
            for (int i = 0; i < fields.Length; i++)
            {
                Console.WriteLine(fields[i]);
            }
            Type attribute = assembly.GetType("Lesson20_特性类库.Player");
            FieldInfo fieldStr = playerType.GetField("name");

            if (fieldStr.GetCustomAttribute(attribute) != null)
            {
                Console.WriteLine("非法操作");
            }
            else
            {
                fieldStr.SetValue(playerObj, "123");
            }
        }
    }
}
