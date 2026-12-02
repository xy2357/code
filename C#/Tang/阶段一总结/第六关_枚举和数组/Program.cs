using System.Text;

namespace 第六关_枚举和数组
{
    internal class Program
    {
        static void Main(string[] args)
        {
            int[,] mat = { { 1, 2, 3 }, { 4, 5, 6 } };
            Console.WriteLine(GetRowSums(mat));
        }
        
        static string GetRowSums(int[,] mat)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < mat.GetLength(0); i++)
            {
                int totalRow = 0;
                for (int j = 0; j < mat.GetLength(1); j++)
                {
                    totalRow += mat[i, j];
                }
                sb.Append($"第{i}行={totalRow};");
            }
            return sb.ToString();
        }
    }
}
