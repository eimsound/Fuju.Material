using Fuju.Styling;

namespace Fuju.Material;

internal interface IMaterialShapeHost
{
    void SetMaterialShape(Func<CornerRadii> shape);
}
