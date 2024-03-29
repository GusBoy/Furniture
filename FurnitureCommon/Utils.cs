using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace FurnitureCommon
{

    public class UrlHelper
    {
        public static string Encode(string str)
        {
            var charClass = String.Format("0-9a-zA-Z{0}", Regex.Escape("-_.!~*'()"));
            string res = Regex.Replace(str,
                String.Format("[^{0}]", charClass),
                new MatchEvaluator(EncodeEvaluator));
            
            return res;
        }

        public static string EncodeEvaluator(Match match)
        {
            return (match.Value == " ") ? "+" : String.Format("%{0:X2}", Convert.ToInt32(match.Value[0]));
        }

        public static string DecodeEvaluator(Match match)
        {
            return Convert.ToChar(int.Parse(match.Value.Substring(1), System.Globalization.NumberStyles.HexNumber)).ToString();
        }

        public static string Decode(string str)
        {
            return Regex.Replace(str.Replace('+', ' '), "%[0-9a-zA-Z][0-9a-zA-Z]", new MatchEvaluator(DecodeEvaluator));
        }
    }


    public static class Utils
    {
        private static Dictionary<string, string> libColors = null;  
        public static string Lib(string srt)
        {
            if (libColors == null)
            {
                libColors = new Dictionary<string, string>();

                libColors.Add("black", "#000000");
                libColors.Add("jetblack", "#343434");
                libColors.Add("licorice", "#1b1212");
                libColors.Add("matteblack", "#28282b");
                libColors.Add("midnightblue", "#191970");
                libColors.Add("onyx", "#353935");
                libColors.Add("azure", "#f0ffff");
                libColors.Add("babyblue", "#89cff0");
                libColors.Add("blue", "#0000ff");
                libColors.Add("bluegray", "#7393b3");
                libColors.Add("bluegreen", "#088f8f");
                libColors.Add("brightblue", "#0096ff");
                libColors.Add("cadetblue", "#5f9ea0");
                libColors.Add("cobaltblue", "#0047ab");
                libColors.Add("cornflowerblue", "#6495ed");
                libColors.Add("darkblue", "#00008b");
                libColors.Add("denim", "#6f8faf");
                libColors.Add("egyptianblue", "#1434a4");
                libColors.Add("electricblue", "#7df9ff");
                libColors.Add("jade", "#00a36c");
                libColors.Add("indigo", "#3f00ff");
                libColors.Add("iris", "#5d3fd3");
                libColors.Add("lightblue", "#add8e6");
                libColors.Add("navyblue", "#000080");
                libColors.Add("neonblue", "#1f51ff");
                libColors.Add("pastelblue", "#a7c7e7");
                libColors.Add("periwinkle", "#ccccff");
                libColors.Add("powderblue", "#b6d0e2");
                libColors.Add("royalblue", "#4169e1");
                libColors.Add("sapphireblue", "#0f52ba");
                libColors.Add("skyblue", "#87ceeb");
                libColors.Add("steelblue", "#4682b4");
                libColors.Add("turquoise", "#40e0d0");
                libColors.Add("ultramarine", "#0437f2");
                libColors.Add("verdigris", "#40b5ad");
                libColors.Add("zaffre", "#0818a8");
                libColors.Add("almond", "#eaddca");
                libColors.Add("brass", "#e1c16e");
                libColors.Add("bronze", "#cd7f32");
                libColors.Add("brown", "#a52a2a");
                libColors.Add("buff", "#daa06d");
                libColors.Add("burgundy", "#800020");
                libColors.Add("burntsienna", "#e97451");
                libColors.Add("burntumber", "#6e260e");
                libColors.Add("camel", "#c19a6b");
                libColors.Add("chestnut", "#954535");
                libColors.Add("chocolate", "#7b3f00");
                libColors.Add("cinnamon", "#d27d2d");
                libColors.Add("coffee", "#6f4e37");
                libColors.Add("cognac", "#834333");
                libColors.Add("copper", "#b87333");
                libColors.Add("cordovan", "#814141");
                libColors.Add("darkbrown", "#5c4033");
                libColors.Add("darkred", "#8b0000");
                libColors.Add("darktan", "#988558");
                libColors.Add("ecru", "#c2b280");
                libColors.Add("fallow", "#c19a6b");
                libColors.Add("fawn", "#e5aa70");
                libColors.Add("garnet", "#9a2a2a");
                libColors.Add("goldenbrown", "#966919");
                libColors.Add("khaki", "#f0e68c");
                libColors.Add("lightbrown", "#c4a484");
                libColors.Add("mahogany", "#c04000");
                libColors.Add("maroon", "#800000");
                libColors.Add("mocha", "#967969");
                libColors.Add("nude", "#f2d2bd");
                libColors.Add("ochre", "#cc7722");
                libColors.Add("olivegreen", "#808000");
                libColors.Add("oxblood", "#4a0404");
                libColors.Add("puce", "#a95c68");
                libColors.Add("redbrown", "#a52a2a");
                libColors.Add("redochre", "#913831");
                libColors.Add("russet", "#80461b");
                libColors.Add("saddlebrown", "#8b4513");
                libColors.Add("sand", "#c2b280");
                libColors.Add("sienna", "#a0522d");
                libColors.Add("tan", "#d2b48c");
                libColors.Add("taupe", "#483c32");
                libColors.Add("tuscanred", "#7c3030");
                libColors.Add("ashgray", "#b2beb5");
                libColors.Add("charcoal", "#36454f");
                libColors.Add("darkgray", "#a9a9a9");
                libColors.Add("glaucous", "#6082b6");
                libColors.Add("gray", "#808080");
                libColors.Add("grey", "#808080");
                libColors.Add("gunmetalgray", "#818589");
                libColors.Add("lightgray", "#d3d3d3");
                libColors.Add("pewter", "#899499");
                libColors.Add("platinum", "#e5e4e2");
                libColors.Add("silver", "#c0c0c0");
                libColors.Add("slategray", "#708090");
                libColors.Add("smoke", "#848884");
                libColors.Add("steelgray", "#71797e");
                libColors.Add("aqua", "#00ffff");
                libColors.Add("aquamarine", "#7fffd4");
                libColors.Add("armygreen", "#454b1b");
                libColors.Add("brightgreen", "#aaff00");
                libColors.Add("cadmiumgreen", "#097969");
                libColors.Add("celadon", "#afe1af");
                libColors.Add("chartreuse", "#dfff00");
                libColors.Add("citrine", "#e4d00a");
                libColors.Add("cyan", "#00ffff");
                libColors.Add("darkgreen", "#023020");
                libColors.Add("emeraldgreen", "#50c878");
                libColors.Add("eucalyptus", "#5f8575");
                libColors.Add("ferngreen", "#4f7942");
                libColors.Add("forestgreen", "#228b22");
                libColors.Add("grassgreen", "#7cfc00");
                libColors.Add("green", "#008000");
                libColors.Add("huntergreen", "#355e3b");
                libColors.Add("junglegreen", "#2aaa8a");
                libColors.Add("kellygreen", "#4cbb17");
                libColors.Add("lightgreen", "#90ee90");
                libColors.Add("limegreen", "#32cd32");
                libColors.Add("lincolngreen", "#478778");
                libColors.Add("malachite", "#0bda51");
                libColors.Add("mintgreen", "#98fb98");
                libColors.Add("mossgreen", "#8a9a5b");
                libColors.Add("neongreen", "#0fff50");
                libColors.Add("nyanza", "#ecffdc");
                libColors.Add("pastelgreen", "#c1e1c1");
                libColors.Add("pear", "#c9cc3f");
                libColors.Add("peridot", "#b4c424");
                libColors.Add("pistachio", "#93c572");
                libColors.Add("robineggblue", "#96ded1");
                libColors.Add("sagegreen", "#8a9a5b");
                libColors.Add("seagreen", "#2e8b57");
                libColors.Add("seafoamgreen", "#9fe2bf");
                libColors.Add("shamrockgreen", "#009e60");
                libColors.Add("springgreen", "#00ff7f");
                libColors.Add("teal", "#008080");
                libColors.Add("vegasgold", "#c4b454");
                libColors.Add("viridian", "#40826d");
                libColors.Add("amber", "#ffbf00");
                libColors.Add("apricot", "#fbceb1");
                libColors.Add("bisque", "#f2d2bd");
                libColors.Add("brightorange", "#ffac1c");
                libColors.Add("burntorange", "#cc5500");
                libColors.Add("butterscotch", "#e3963e");
                libColors.Add("cadmiumorange", "#f28c28");
                libColors.Add("coral", "#ff7f50");
                libColors.Add("coralpink", "#f88379");
                libColors.Add("darkorange", "#8b4000");
                libColors.Add("desert", "#fad5a5");
                libColors.Add("gamboge", "#e49b0f");
                libColors.Add("goldenyellow", "#ffc000");
                libColors.Add("goldenrod", "#daa520");
                libColors.Add("lightorange", "#ffd580");
                libColors.Add("mango", "#f4bb44");
                libColors.Add("navajowhite", "#ffdead");
                libColors.Add("neonorange", "#ff5f1f");
                libColors.Add("orange", "#ffa500");
                libColors.Add("pastelorange", "#fac898");
                libColors.Add("peach", "#ffe5b4");
                libColors.Add("persimmon", "#ec5800");
                libColors.Add("pinkorange", "#f89880");
                libColors.Add("poppy", "#e35335");
                libColors.Add("pumpkinorange", "#ff7518");
                libColors.Add("redorange", "#ff4433");
                libColors.Add("safetyorange", "#ff5f15");
                libColors.Add("salmon", "#fa8072");
                libColors.Add("seashell", "#fff5ee");
                libColors.Add("sunsetorange", "#fa5f55");
                libColors.Add("tangerine", "#f08000");
                libColors.Add("terracotta", "#e3735e");
                libColors.Add("amaranth", "#9f2b68");
                libColors.Add("cerise", "#de3163");
                libColors.Add("claret", "#811331");
                libColors.Add("crimson", "#dc143c");
                libColors.Add("darkpink", "#aa336a");
                libColors.Add("dustyrose", "#c9a9a6");
                libColors.Add("fuchsia", "#ff00ff");
                libColors.Add("hotpink", "#ff69b4");
                libColors.Add("lightpink", "#ffb6c1");
                libColors.Add("magenta", "#ff00ff");
                libColors.Add("millennialpink", "#f3cfc6");
                libColors.Add("mulberry", "#770737");
                libColors.Add("neonpink", "#ff10f0");
                libColors.Add("orchid", "#da70d6");
                libColors.Add("pastelpink", "#f8c8dc");
                libColors.Add("pastelred", "#faa0a0");
                libColors.Add("pink", "#ffc0cb");
                libColors.Add("plum", "#673147");
                libColors.Add("purple", "#800080");
                libColors.Add("raspberry", "#e30b5c");
                libColors.Add("redpurple", "#953553");
                libColors.Add("rose", "#f33a6a");
                libColors.Add("rosegold", "#e0bfb8");
                libColors.Add("rosered", "#c21e56");
                libColors.Add("rubyred", "#e0115f");
                libColors.Add("thistle", "#d8bfd8");
                libColors.Add("watermelonpink", "#e37383");
                libColors.Add("brightpurple", "#bf40bf");
                libColors.Add("byzantium", "#702963");
                libColors.Add("eggplant", "#483248");
                libColors.Add("lavender", "#e6e6fa");
                libColors.Add("lightpurple", "#cbc3e3");
                libColors.Add("lightviolet", "#cf9fff");
                libColors.Add("lilac", "#aa98a9");
                libColors.Add("mauve", "#e0b0ff");
                libColors.Add("mauvetaupe", "#915f6d");
                libColors.Add("pastelpurple", "#c3b1e1");
                libColors.Add("quartz", "#51414f");
                libColors.Add("tyrianpurple", "#630330");
                libColors.Add("violet", "#7f00ff");
                libColors.Add("wisteria", "#bdb5d5");
                libColors.Add("bloodred", "#880808");
                libColors.Add("brickred", "#aa4a44");
                libColors.Add("brightred", "#ee4b2b");
                libColors.Add("cadmiumred", "#d22b2b");
                libColors.Add("cardinalred", "#c41e3a");
                libColors.Add("carmine", "#d70040");
                libColors.Add("cherry", "#d2042d");
                libColors.Add("falured", "#7b1818");
                libColors.Add("marsala", "#986868");
                libColors.Add("neonred", "#ff3131");
                libColors.Add("red", "#ff0000");
                libColors.Add("scarlet", "#ff2400");
                libColors.Add("venetianred", "#a42a04");
                libColors.Add("vermillion", "#e34234");
                libColors.Add("wine", "#722f37");
                libColors.Add("alabaster", "#edeade");
                libColors.Add("beige", "#f5f5dc");
                libColors.Add("bonewhite", "#f9f6ee");
                libColors.Add("cornsilk", "#fff8dc");
                libColors.Add("cream", "#fffdd0");
                libColors.Add("eggshell", "#f0ead6");
                libColors.Add("ivory", "#fffff0");
                libColors.Add("linen", "#e9dcc9");
                libColors.Add("offwhite", "#faf9f6");
                libColors.Add("parchment", "#fcf5e5");
                libColors.Add("pearl", "#e2dfd2");
                libColors.Add("vanilla", "#f3e5ab");
                libColors.Add("white", "#ffffff");
                libColors.Add("brightyellow", "#ffea00");
                libColors.Add("cadmiumyellow", "#fdda0d");
                libColors.Add("canaryyellow", "#ffff8f");
                libColors.Add("darkyellow", "#8b8000");
                libColors.Add("flax", "#eedc82");
                libColors.Add("gold", "#ffd700");
                libColors.Add("icterine", "#fcf55f");
                libColors.Add("jasmine", "#f8de7e");
                libColors.Add("lemonyellow", "#fafa33");
                libColors.Add("maize", "#fbec5d");
                libColors.Add("mustardyellow", "#ffdb58");
                libColors.Add("naplesyellow", "#fada5e");
                libColors.Add("pastelyellow", "#fffaa0");
                libColors.Add("saffron", "#f4c430");
                libColors.Add("wheat", "#f5deb3");
                libColors.Add("yellow", "#ffff00");
                libColors.Add("yelloworange", "#ffaa33");
                libColors.Add("lighttan", "#fbeeac"); 
                libColors.Add("stone", "#888c8d");
                libColors.Add("multigray", "#646c64");
                libColors.Add("champagne", "#faeec8");
                libColors.Add("walnut", "#773F1A");
                libColors.Add("lake", "#4BB6EF ");
                libColors.Add("whitewash", "#e2d1d0");
                libColors.Add("darktaupe", "#432c22");
                libColors.Add("cappuccino", "#C5AB9F");
                libColors.Add("ink", "#395F83");
                libColors.Add("cloud", "#C6B8B1");
                libColors.Add("graphite", "#5C5954");
                libColors.Add("pebble", "#CBC0BE");
                libColors.Add("putty", "#9C968A");
                libColors.Add("espresso", "#60392A");
                libColors.Add("spa", "#7088AC");
                libColors.Add("frost", "#E3E2E0");
                libColors.Add("sterling", "#BAB8B4");
                libColors.Add("chalk", "#E4DFD2");
                libColors.Add("warmbrown", "#A57A4C");
                libColors.Add("two-tonebrown", "#A57A4C");
                libColors.Add("distressedgray", "#655445");
                libColors.Add("distressedbrown", "#564640");
                libColors.Add("metallicgray", "#757471");
                libColors.Add("natural", "#FAEADF");
                libColors.Add("vintagewhite", "#E5E5DB");
                libColors.Add("multi", "#FFFFFF");
                libColors.Add("oatmeal", "#CAC8C6");
                libColors.Add("honey", "#D8B381");
                libColors.Add("chrome", "#555146");
                libColors.Add("chromefinish", "#555146"); 
                libColors.Add("almostblack", "#000000");
                libColors.Add("sable", "#655A54");
                libColors.Add("mediumbrown", "#663D30");
                libColors.Add("nutmeg", "#B8906C");
                libColors.Add("harness", "#59372E");
                libColors.Add("two-tone", "#ffffff");
                libColors.Add("cobblestone", "#E1DDD6");
                libColors.Add("thyme", "#86614C"); 
                libColors.Add("concrete", "#4B4338");
                libColors.Add("slate", "#5C615F"); 
                libColors.Add("midnight", "#484442");
                libColors.Add("teak", "#675A55");
                libColors.Add("bark", "#6D5541");
                libColors.Add("driftwood", "#675A4A");
                libColors.Add("twilight", "#6E7881");
                libColors.Add("birch", "#f8dfa1");
                libColors.Add("brushednickel", "#73706f");
                libColors.Add("darkbronze", "#804a00");
                libColors.Add("brushedsilver", "#804a00");
                libColors.Add("titanium", "#878681");
                libColors.Add("darkcharcoalgray", "#333333");
                libColors.Add("dovegray", "#c4c8c5");
                libColors.Add("grain", "#E4C798");
                libColors.Add("tealblue", "#367588");
                libColors.Add("washedbrown", "#e3ded9");
                libColors.Add("wroughtiron", "#4A4B4C");
                libColors.Add("metallic", "#aaa9ad");
                libColors.Add("maple", "#bb9351");
                libColors.Add("mirror", "#d4e1ec");
                libColors.Add("sage", "#B2AC88");
                libColors.Add("shadow", "#8a795d");
                libColors.Add("otter", "#7f674f");
                libColors.Add("gunmetal", "#8D918D");
                libColors.Add("burnishedbrown", "#a17a74");
                libColors.Add("flower", "#f4bfc7");
                libColors.Add("rust", "#B7410E");
                libColors.Add("oyster", "#D7C9B1");
                libColors.Add("patina", "#67968A");
                libColors.Add("rainforest", "#00755e");
                libColors.Add("spice", "#623A2B");
                libColors.Add("clear", "#ffffff");
                libColors.Add("two-tonewhite", "#ffffff");
                libColors.Add("coconut", "#965a3e");
                libColors.Add("fog", "#DCDBDF");
                libColors.Add("storm", "#2e6464");
                libColors.Add("brindle", "#af580f"); 
                libColors.Add("lightnatural", "#fdf3c6");
                libColors.Add("umber", "#635147");  
                libColors.Add("bone", "#e3dac9"); 
                libColors.Add("earth", "#735e55");
                libColors.Add("auburn", "#9d3e0c"); 
                libColors.Add("fossil", "#bbb3ae"); 
                libColors.Add("caramel", "#85461e");
                libColors.Add("dune", "#d5c0a1");
                libColors.Add("cocoa", "#875F42");
                libColors.Add("sapphire", "#2138AB");   
                libColors.Add("ocean", "#017B92"); 
                libColors.Add("gravel", "#4A444B");  
                libColors.Add("ash", "#C6C3B5"); 
                libColors.Add("sandstone", "#796D62");
                libColors.Add("anchor", "#a39e98");
                libColors.Add("tumbleweed", "#dea681");
                libColors.Add("oak", "#c6a27e");
               
                libColors.Add("steel", "#71797e");

            }

            if ( libColors.ContainsKey(srt))
            {
                return libColors[srt];
            }
            return null;
        }

        private static char[] hexDigits = {
         '0', '1', '2', '3', '4', '5', '6', '7',
         '8', '9', 'A', 'B', 'C', 'D', 'E', 'F'};
        public static string HexColor(string colorName)
        {
            try
            {
                if (colorName == null) return "Unknown";

                if (colorName.Contains("/"))
                {
                    var array = colorName.Split('/');
                    if (array.Length > 1)
                    {
                        if (array[1].ToLower() != "clear")
                        {
                            colorName = array[1];
                        }
                        else
                        {
                            colorName = array[0];
                        }
                    }
                }

                var color1 = Lib(colorName.Replace(" ","").ToLower().Replace("antique", "").Replace("finish", ""));
                if( !String.IsNullOrEmpty(color1) )
                {
                    return color1;
                }


                var color = ColorTranslator.FromHtml(colorName.Replace(" ", ""));


                byte[] bytes = new byte[3];
                bytes[0] = color.R;
                bytes[1] = color.G;
                bytes[2] = color.B;
                char[] chars = new char[bytes.Length * 2];
                for (int i = 0; i < bytes.Length; i++)
                {
                    int b = bytes[i];
                    chars[i * 2] = hexDigits[b >> 4];
                    chars[i * 2 + 1] = hexDigits[b & 0xF];
                }

                return "#" + new string(chars);

            }catch(Exception )
            {
                return null;
            }
        }


        public static string  CreateProductName4Export(MainProductDirect item)
        {
            return CreateProductName4ExportDirect(item.Info);
        }

          public static string  CreateProductName4ExportShort(ProductDirect item)
        {
            string perBox = string.Empty;
            if(item.qtyPerBox>1)
            {
                perBox = " (Set of " + item.qtyPerBox + ")";
                 if( item.alternateDescription3.Contains(perBox))
                {
                    perBox = "";
                }
            }
            string colorOrStyle = item.color != null ? item.color.Replace("/", " ") : item.style;
            return (colorOrStyle+" "+(item.alternateDescription3 +"").Replace(item.seriesName, "") + " " +perBox).Replace("  "," ").Trim();
        }
         public static  double RoundDownToNintyNine(double number)
        {
            if (number < 1)
            {
                return 0.99;
            }

            if (number < 100)
            {
                double intPart = Math.Truncate(number);
                double floatPart = number - intPart;
                if (floatPart < 0.5)
                {
                    return (intPart - 1) + 0.99;
                }
                else
                {
                    return intPart + 0.99;
                }
            }
            else
            {
                double tenPart = Math.Truncate(number / 10) * 10;
                double dozenPart = number - tenPart;
                if (dozenPart < 5)
                {
                    return (tenPart - 10) + 9.99;
                }
                else
                {
                    return tenPart + 9.99;
                }
            }
        }

      
         public static string  CreateProductName4ExportDirect(ProductDirect item)
        {
            if (item.sku.StartsWith("CST-"))
            {
               var brandCoaster = CleanString(item.BrandName) + "";
                                
               return brandCoaster+" "+CleanString( item.friendlyDescription );
            }
            else
            {
                var brand = CleanString(item.BrandName) + "";
                if (brand.Contains("Ashley"))
                {
                    brand = "Ashley";
                }
                string perBox = string.Empty;
                if (item.qtyPerBox > 1)
                {
                    perBox = " (Set of " + item.qtyPerBox + ")";
                    if ((item.alternateDescription3 + "").Contains(perBox))
                    {
                        perBox = "";
                    }
                }
                string colorOrStyle = item.color != null ? item.color.Replace("/", " ") : item.style;

                string prodName = (item.alternateDescription3 + "") == "" ? item.friendlyDescription : item.alternateDescription3;

                if (!String.IsNullOrEmpty(item.seriesName))
                {
                    prodName = prodName.Replace(item.seriesName + "", "");
                }

                string side = "";
                if (item.Side == "R")
                {
                    side = " Right Arm";
                }

                if (item.Side == "L")
                {
                    side = " Left Arm";
                }
                string sresult = (brand + " " + item.seriesName + " " + colorOrStyle + " " + prodName + " " + perBox + " " + side).Replace("  ", " ").Trim();

                return sresult;
            }
        }

        public static string SubString(string str,string strIn)
        {
            var indexVar = str.IndexOf(strIn);
            if (indexVar != -1)
            {
                str = str.Substring(0, indexVar);
            }
            return str;
        }

        public static string CleanString(string inp)
        {
            if (inp == null) return "";

            return new String(inp.Where(c => Char.IsLetterOrDigit(c) || c=='/' || c==' ').ToArray()).Trim();

            //return inp.Replace(" ", "").Replace("(", "").Replace(")", "").Replace(",", "").Replace("&","").Replace("®", "");
        }

        public  static string UrlWellFormed(string url)
        {
            //https://www.ashleydirect.com/Graphics/NMI_II_A1000590_Q2 JUN 2021_BIG.jpg
            if( String.IsNullOrEmpty(url))
            {
                return null;
            }

            return url.Replace(" ", "%20");
        }


        public static string CustomNameUrlFormed(string url)
        {
           var sta = url.ToCharArray();

            List<char> list = new List<char>();

            foreach(var c in sta)
            {
                if ( Char.IsLetterOrDigit(c) || c==' ')
                {
                    if (c == ' ')
                    {
                        list.Add('-');
                    }
                     else
                     {
                       list.Add(Char.ToLower(c));
                     }
                }

            }

            string res= new string(list.ToArray()).Replace("--","-").Trim('-');
             
            return   res;
        }
    }

    public class Algo
    {
        public class Box
        {
            public float Height { get; set; }
            public float Width { get; set; }
            public float Depth { get; set; }
        }

      public static Box CalculateOptimalSpace(List<Box> boxes)
    {
        boxes = boxes.OrderByDescending(b => b.Height).ToList();

        float maxHeight = 0, maxWidth = 0, maxDepth = 0;
        List<float> heights = new List<float>();
        List<float> widths = new List<float>();
        List<float> depths = new List<float>();

        foreach (Box box in boxes)
        {
            heights.Add(box.Height);
            maxHeight = Math.Max(maxHeight, box.Height);
            widths.Add(box.Width);
            maxWidth = Math.Max(maxWidth, box.Width);
            depths.Add(box.Depth);
            maxDepth = Math.Max(maxDepth, box.Depth);
        }

        float[] levels = new float[Convert.ToInt32(maxHeight) + 1];

        foreach (float width in widths)
        {
            int minIndex = Array.IndexOf(levels, levels.Where((val, idx) => val < width && idx < levels.Length - 1).Min());
            levels[minIndex] = Math.Max(levels[minIndex], width);
        }

        maxWidth = levels.Max();

        float[] rows = new float[Convert.ToInt32(maxWidth) + 1];

        foreach (float level in levels)
        {
            foreach (float depth in depths.Where(d => widths[depths.IndexOf(d)] == level))
            {
                int minIndex = Array.IndexOf(rows, rows.Where((val, idx) => val < depth && idx < rows.Length - 1).Min());
                rows[minIndex] = Math.Max(rows[minIndex], depth);
            }
        }

        maxDepth = rows.Max();

       return new Box() { Height = maxHeight, Width = maxWidth, Depth = maxDepth };
    }
    }
}
