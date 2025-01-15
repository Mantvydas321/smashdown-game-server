namespace Smashdown.API.Infrastructure;

public static class StaticFileCachePolicy
{
    public static StaticFileOptions CreateStaticFileOptions()
    {
        var staticFileOptions = new StaticFileOptions
        {
            OnPrepareResponse = context =>
            {
                context.Context.Response.Headers.Append("Cache-Control", "no-cache");
            }
        };

        return staticFileOptions;
    }
}