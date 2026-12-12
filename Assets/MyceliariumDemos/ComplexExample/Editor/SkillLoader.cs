using AtMycelia;
using AtMycelia.Myceliarium;

namespace ComplexExample
{
	public class SkillLoader : ImmediateEntryLoader
	{
		protected override object Read()
		{
			return SOUtils.EnsureSOExists<SkillRegistry>("ComplexExample", "SkillRegistry");
		}
	}
}
