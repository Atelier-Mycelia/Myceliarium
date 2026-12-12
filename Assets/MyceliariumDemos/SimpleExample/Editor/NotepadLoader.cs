using AtMycelia;
using AtMycelia.Myceliarium;

namespace SimpleExample
{
    public class NotepadLoader : ImmediateEntryLoader
    {
        protected override object Read()
        {
            return SOUtils.EnsureSOExists<NoteContents>("SimpleExample", "NotepadContents");
        }
    }
}
