namespace Dilcore.WebApp.Services;

public interface IAppNavigator
{
    void ToHome(bool forceLoad = false);
    void ToLogin();
    void ToLogout();
    void ToRegister();
    void ToTenantWorkspace(string tenantSystemName);
}
