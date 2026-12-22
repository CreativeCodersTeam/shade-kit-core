using System.Text;
using CreativeCoders.ShadeKit.Core.Skills;
using CreativeCoders.ShadeKit.Core.Skills.Transformation;

namespace CreativeCoders.ShadeKit.Core.UnitTests.Skills.Planning;

/// <summary>
/// Replaces the content of every file with the name of the target.
/// </summary>
internal sealed class TargetNameStep : ISkillTransformation
{
    public IReadOnlyList<SkillFile> Apply(SkillTransformationContext context, IReadOnlyList<SkillFile> files)
    {
        return files
            .Select(file => file with { Content = Encoding.UTF8.GetBytes(context.Target.ToString()) })
            .ToList();
    }
}
