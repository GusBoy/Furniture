namespace AvalableModel
{
    public class Rootobject
    {
        public Child[] children { get; set; }
        public string name { get; set; }
    }

    public class Child
    {
        public string name { get; set; }
        public Child1[] children { get; set; }
        public string colname { get; set; }
    }

    public class Child1
    {
        public string name { get; set; }
        public string group { get; set; }
        public int value { get; set; }
        public string colname { get; set; }
    }
}