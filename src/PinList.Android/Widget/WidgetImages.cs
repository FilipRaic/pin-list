using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Android.Content;
using Android.Graphics;
using Android.Widget;
using Icon = Android.Graphics.Drawables.Icon;

namespace PinList.Android;

/// <summary>
/// The images of the home screen widget, sent to the launcher in their final color.
/// <para>
/// The launcher must never color them itself (setColorFilter, setImageAlpha or android:tint in a layout). Android's
/// own launcher code gives every view its own copy of the color. The launcher of HyperOS 4 (Xiaomi) is written from
/// scratch and doesn't: there, all views that show the same image share one color, also in other widgets, and the last
/// one set wins. A pink list got the dark gray of another widget or of the layout, under text meant for pink.
/// </para>
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Runs inside Android's launcher widgets.")]
static class WidgetImages
{
    /// <summary>More than the colors of one screen full of widgets. The images are small and quick to draw again.</summary>
    const int MaxDrawn = 100;

    static readonly Dictionary<(int image, uint argb, int density), Bitmap> Drawn = new();

    /// <summary>The background: each list color has its own image (Resources/drawable/widget_shape_*.xml).</summary>
    public static void SetBackground(Context context, RemoteViews views, WidgetLook look) =>
        views.SetImageViewResource(Resource.Id.widget_background,
            context.Resources!.GetIdentifier(look.Shape, "drawable", context.PackageName));

    /// <summary>
    /// An icon of the widget's header. It's sent as an Icon, since the launcher of HyperOS 4 can keep showing the old
    /// picture when a view that stays gets another bitmap.
    /// </summary>
    public static void SetIcon(Context context, RemoteViews views, int viewId, int image, uint argb) =>
        views.SetImageViewIcon(viewId, Icon.CreateWithBitmap(Draw(context, image, argb)));

    /// <summary>
    /// An icon in a row of the list. It's sent as a bitmap, since Android sends equal bitmaps of a list only once.
    /// With an Icon in every row, a long list would be too big to send.
    /// </summary>
    public static void SetRowIcon(Context context, RemoteViews views, int viewId, int image, uint argb) =>
        views.SetImageViewBitmap(viewId, Draw(context, image, argb));

    /// <summary>A white image drawn in this color, including the color's transparency.</summary>
    static Bitmap Draw(Context context, int image, uint argb)
    {
        var metrics = context.Resources!.DisplayMetrics!;
        var key = (image, argb, (int)metrics.DensityDpi);
        lock (Drawn) // the launcher asks for rows on other threads
        {
            if (Drawn.TryGetValue(key, out var done)) return done;

            var drawable = context.GetDrawable(image)!.Mutate()!;
            drawable.SetTint(unchecked((int)argb));
            drawable.SetBounds(0, 0, drawable.IntrinsicWidth, drawable.IntrinsicHeight);
            var bitmap = Bitmap.CreateBitmap(metrics, drawable.IntrinsicWidth, drawable.IntrinsicHeight, Bitmap.Config.Argb8888!)!;
            using (var canvas = new Canvas(bitmap)) drawable.Draw(canvas);

            // Shared memory: Android cuts a widget's list off at 800 KB, and otherwise every row's icons count in full
            if (System.OperatingSystem.IsAndroidVersionAtLeast(31)) bitmap = bitmap.AsShared()!;

            if (Drawn.Count >= MaxDrawn) Drawn.Clear();
            return Drawn[key] = bitmap;
        }
    }
}
