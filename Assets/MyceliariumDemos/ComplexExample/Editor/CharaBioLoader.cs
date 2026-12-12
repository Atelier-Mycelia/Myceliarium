using AtMycelia;
using AtMycelia.Myceliarium;

namespace ComplexExample
{
	public class CharaBioLoader : ImmediateEntryLoader
	{
		protected override object Read()
		{
			return SOUtils.EnsureSOExists<CharaBioRegistry>("ComplexExample", "CharaBioRegistry");
		}
	}
}
