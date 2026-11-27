using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Gms.Auth.Api.SignIn;
using Android.Gms.Common.Apis;

namespace Gerencia_AMA;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    private const int GoogleSignInRequestCode = 9001;
    private static TaskCompletionSource<string?>? _googleSignInCompletion;
    public static MainActivity? Current { get; private set; }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Current = this;
        base.OnCreate(savedInstanceState);
    }

    public static Task<string?> SignInWithGoogleAsync(string clientId)
    {
        if (Current == null)
            throw new InvalidOperationException("A atividade Android ainda não foi inicializada.");

        _googleSignInCompletion = new TaskCompletionSource<string?>();
        var options = new GoogleSignInOptions.Builder(GoogleSignInOptions.DefaultSignIn)
            .RequestIdToken(clientId)
            .RequestEmail()
            .Build();
        Current.StartActivityForResult(GoogleSignIn.GetClient(Current, options).SignInIntent, GoogleSignInRequestCode);
        return _googleSignInCompletion.Task;
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode != GoogleSignInRequestCode || _googleSignInCompletion == null) return;

        if (resultCode != Result.Ok || data == null)
        {
            _googleSignInCompletion.TrySetResult(null);
            _googleSignInCompletion = null;
            return;
        }

        try
        {
            var accountTask = GoogleSignIn.GetSignedInAccountFromIntent(data);
            var account = accountTask.IsSuccessful ? accountTask.Result as GoogleSignInAccount : null;
            _googleSignInCompletion.TrySetResult(account?.IdToken);
        }
        catch
        {
            _googleSignInCompletion.TrySetResult(null);
        }
        finally
        {
            _googleSignInCompletion = null;
        }
    }
}
