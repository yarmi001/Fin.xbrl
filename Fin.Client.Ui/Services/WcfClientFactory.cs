using System;
using System.Configuration;
using System.ServiceModel;
using Fin.Contracts.Services;

namespace Fin.Client.Ui.Services
{
    public sealed class WcfClientFactory
    {
        private readonly NetTcpBinding _binding;

        public WcfClientFactory()
        {
            _binding = new NetTcpBinding(SecurityMode.Transport)
            {
                MaxReceivedMessageSize = 10 * 1024 * 1024
            };
            _binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.Windows;
        }

        public IBuildService CreateBuild()
        {
            var address = ConfigurationManager.AppSettings["Wcf.BuildEndpoint"] ?? "net.tcp://localhost:8081/Build";
            return CreateChannel<IBuildService>(address);
        }

        public IValidationService CreateValidation()
        {
            var address = ConfigurationManager.AppSettings["Wcf.ValidationEndpoint"] ?? "net.tcp://localhost:8081/Validation";
            return CreateChannel<IValidationService>(address);
        }

        public IXbrlService CreateXbrl()
        {
            var address = ConfigurationManager.AppSettings["Wcf.XbrlEndpoint"] ?? "net.tcp://localhost:8081/Xbrl";
            return CreateChannel<IXbrlService>(address);
        }

        private T CreateChannel<T>(string address)
        {
            var factory = new ChannelFactory<T>(_binding, new EndpointAddress(address));
            return factory.CreateChannel();
        }

        public static void SafeClose(object channel)
        {
            var client = channel as ICommunicationObject;
            if (client == null) return;
            try
            {
                if (client.State == CommunicationState.Faulted)
                    client.Abort();
                else
                    client.Close();
            }
            catch (Exception)
            {
                try { client.Abort(); } catch { /* ignore */ }
            }
        }
    }
}
