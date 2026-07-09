using System;
using System.Reflection;
using System.Linq;

namespace TestApp 
{
    class Program
    {
        static void Main(string[] args)
        {
            var type = typeof(QuestPDF.Fluent.DocumentOperation);
            if (type == null) {
                Console.WriteLine("Type not found");
                return;
            }
            Console.WriteLine("Methods of DocumentOperation:");
            foreach (var met in type.GetMethods(BindingFlags.Public | BindingFlags.Static).Select(m => m.Name).Distinct())
            {
                Console.WriteLine(met);
            }
        }
    }
}
