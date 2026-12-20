using System.Linq;
using System.Threading.Tasks;
using Content.Server.Administration.Managers;
using Robust.Server.ServerStatus;

namespace Content.Server._SE.Administration;

public sealed partial class AdminListEndpoint : EntitySystem
{
    [Dependency] private IStatusHost _statusHost = default!;
    [Dependency] private IAdminManager _adminManager = default!;

    private const string DefaultRank = "Администратор";

    public override void Initialize()
    {
        base.Initialize();
        _statusHost.AddHandler(HandleRequest);
    }

    private async Task<bool> HandleRequest(IStatusHandlerContext context)
    {
        if (!context.IsGetLike || context.Url.AbsolutePath != "/status/admins")
            return false;

        var admins = _adminManager.ActiveAdmins
            .Select(session =>
            {
                var data = _adminManager.GetAdminData(session);
                return new
                {
                    name = session.Name,
                    rank = string.IsNullOrWhiteSpace(data?.Title)
                        ? DefaultRank
                        : data.Title,
                };
            });

        await context.RespondJsonAsync(new { admins });
        return true;
    }
}
