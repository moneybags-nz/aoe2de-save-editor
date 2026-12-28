using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Stockpile
{
    internal static class Values
    {
        public const int Count=6, Max=1000000;
        public static readonly int[] Order={3,2,0,1,4,5};
        public static readonly string[] Names={"Gold","Stone","Food","Wood","Housing capacity","Population limit"};
        public static readonly int[] Id={3,2,0,1,4,32};
        public static float Current(PlayerHint item,int i)
        {
            return i==4 ? item.Human[4]+item.Human[11] : item.Human[Id[i]];
        }
        // The save contains free housing, which can be negative. Never edit
        // the unit count to simulate housing or to force a lower population.
        public static float Stored(PlayerHint item,int i,float target)
        {
            return i==4 ? target-item.Human[11] : (float)target;
        }
        public static string Display(float n) {return ((double)n).ToString("#,0.###",CultureInfo.InvariantCulture);}
        public static float Parse(string input,int i)
        {
            string t=input.Trim();
            if(t.Length==0)return -1;
            double v;
            if((i>=4 && t.Contains(".")) || !Regex.IsMatch(t,@"\A(?:[0-9]+|[0-9]{1,3}(?:,[0-9]{3})+)(?:\.[0-9]{1,3})?\z") ||
                !double.TryParse(t.Replace(",",""),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v) ||
                v>Max || (i==5 && v<1))throw Invalid(i);
            return (float)v;
        }
        static ArgumentException Invalid(int i)
        {
            return new ArgumentException("For "+Names[i].ToLowerInvariant()+", enter "+(i<4?"an amount":"a whole number")+" from "+(i==5?"1":"0")+" to 1,000,000.");
        }
        public static int[] Changes(PlayerHint item,float[] targets)
        {
            if(item==null)throw new ArgumentException("Open a single-player save first.");
            if(targets==null || targets.Length!=Count)throw new ArgumentException("Six values are required.");
            for(int i=0;i<Count;i++){
                float v=targets[i];
                if(v==-1)continue;
                if(float.IsNaN(v) || v<0 || v>Max || (i>=4 && v!=Math.Floor(v)) || (i==5 && v==0))throw Invalid(i);
            }
            if(targets.All(x=>x<0))throw new ArgumentException("Enter at least one value. Blank fields stay unchanged.");
            var changes=Order.Where(i=>targets[i]>=0 && item.Human[Id[i]]!=Stored(item,i,targets[i])).ToArray();
            if(changes.Length==0)throw new ArgumentException("Those values are already saved. No changes made.");
            return changes;
        }
    }
}
