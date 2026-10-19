using Lighden.View;

namespace Lighden;

partial class LighdenViewModel : IParameterGroup
{
    public void BeginGroupEdit() => controller?.BeginGroupEditParameters();

    public void EndGroupEdit() => controller?.EndGroupEditParameters();
}
