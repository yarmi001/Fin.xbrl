using System;
using System.Security.Principal;
using System.ServiceModel;

namespace Fin.Service.Wcf
{
    internal static class SecurityHelper
    {
        public const string BuildersGroup = "FinBuilders";
        public const string ValidatorsGroup = "FinValidators";
        public const string ApproversGroup = "FinApprovers";
        public const string ViewersGroup = "FinViewers";

        public static void EnsureRole(string groupName)
        {
#if DEBUG
            if (ServiceSecurityContext.Current == null
                || ServiceSecurityContext.Current.WindowsIdentity == null
                || !ServiceSecurityContext.Current.WindowsIdentity.IsAuthenticated)
            {
                return;
            }
#endif
            var identity = TryGetWindowsIdentity();
            if (identity == null)
            {
#if DEBUG
                return;
#else
                throw new FaultException("Authentication required.");
#endif
            }

            var principal = new WindowsPrincipal(identity);
            if (principal.IsInRole(groupName) || principal.IsInRole("FinAdmins"))
            {
                return;
            }

#if DEBUG
            return;
#else
            throw new FaultException("Access denied. Required group: " + groupName);
#endif
        }

        public static string CurrentUserName()
        {
            var identity = TryGetWindowsIdentity();
            if (identity != null && !string.IsNullOrWhiteSpace(identity.Name))
            {
                return identity.Name;
            }

            return Environment.UserName;
        }

        private static WindowsIdentity TryGetWindowsIdentity()
        {
            try
            {
                if (ServiceSecurityContext.Current != null
                    && ServiceSecurityContext.Current.WindowsIdentity != null)
                {
                    return ServiceSecurityContext.Current.WindowsIdentity;
                }
            }
            catch
            {
                // Host without security context (debug).
            }

            return WindowsIdentity.GetCurrent();
        }
    }
}
