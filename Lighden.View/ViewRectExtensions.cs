using VpBridge;

namespace Lighden.View;

public static class ViewRectExtensions
{
    extension(ViewRect viewRect)
    {
        public int Width => viewRect.Right - viewRect.Left;

        public int Height => viewRect.Bottom - viewRect.Top;
    }
}
