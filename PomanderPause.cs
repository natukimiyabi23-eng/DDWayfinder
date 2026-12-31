using System;
using System.Diagnostics;
using System.Threading;
namespace DDWayfinder;
internal sealed class PomanderPause
{
    private long until;
    private volatile bool transformed;
    public bool Active => transformed || Stopwatch.GetTimestamp() < Interlocked.Read(ref until);
    public void UpdateTransformation(bool active) => transformed=active;
    public bool Request(int milliseconds)
    {
        if(milliseconds<1 || milliseconds>60000)return false;
        var end=Stopwatch.GetTimestamp()+(long)(milliseconds/1000d*Stopwatch.Frequency);
        long old;
        do { old=Interlocked.Read(ref until); if(old>=end)return true; }
        while(Interlocked.CompareExchange(ref until,end,old)!=old);
        return true;
    }
}
