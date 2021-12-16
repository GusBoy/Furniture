using System;
using System.IO;

namespace Load
{
    class Program
    {
        static void Main(string[] args)
        {
            string path = @"C:\Projects\orange5\Furniture\Load\bin\Files\";

            FurnitureAPI api = new FurnitureAPI();

            int pages = 1;
            for (var i = 0; i < pages; i++)
            {

                var data = api.GetList(i,300);
                if (i == 0)
                {
                    pages = data.metadata.totalRecords / 300;
                }

                using (StreamWriter sw = File.CreateText(path+i+".json"))
                {
                    sw.WriteLine(data.JsonData);
                }
                Console.Write(i + " ");

            }







        }
    }
}
