using System;
using System.Configuration;
using System.IO;

namespace Load
{
    class Program
    {
        static void Main(string[] args)
        {
            string path = ConfigurationManager.AppSettings["path"]; // @"C:\Projects\orange5\Furniture\Load\bin\Files\";

            FurnitureAPI api = new FurnitureAPI();

            int pages = 1;
            for (var i = 0; i < pages; i++)
            {

                var data = api.GetList(i,300);
                if (i == 0)
                {
                    pages = data.metadata.totalRecords / 300+2;
                }
                string nameFile = (i < 10) ? ("0" + i) : ("" + i);
                using (StreamWriter sw = File.CreateText(path+ nameFile + ".json"))
                {
                    sw.WriteLine(data.JsonData);
                }
                Console.Write(i + " ");

            }







        }
    }
}
