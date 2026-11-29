using System;
using System.ServiceModel;
using System.ServiceModel.Description;
using Fin.Core.Interfaces;
using Fin.Data.Logging;
using Fin.Data.Oracle;

namespace Fin.Service.Wcf
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            var logger = (ILogger)new NLogLogger("Fin.Service.Wcf");
            Func<IUnitOfWork> uowFactory = () => new OracleUnitOfWork(new OracleConnectionFactory());

            var buildService = new BuildService(uowFactory, logger);
            var validationService = new ValidationService(uowFactory, logger);
            var xbrlService = new XbrlService(uowFactory, logger);

            var binding = CreateBinding();

            ServiceHost buildHost = null;
            ServiceHost validationHost = null;
            ServiceHost xbrlHost = null;

            try
            {
                buildHost = CreateHost(buildService, typeof(Fin.Contracts.Services.IBuildService),
                    "net.tcp://localhost:8081/Build", binding);
                validationHost = CreateHost(validationService, typeof(Fin.Contracts.Services.IValidationService),
                    "net.tcp://localhost:8081/Validation", binding);
                xbrlHost = CreateHost(xbrlService, typeof(Fin.Contracts.Services.IXbrlService),
                    "net.tcp://localhost:8081/Xbrl", binding);

                buildHost.Open();
                validationHost.Open();
                xbrlHost.Open();

                logger.Info("Fin.Service.Wcf listening on net.tcp://localhost:8081/{Build,Validation,Xbrl}");
                Console.WriteLine("Fin.Service.Wcf started. Press Enter to stop...");
                Console.ReadLine();
            }
            catch (Exception ex)
            {
                logger.Error("Host failed to start", ex);
                Console.Error.WriteLine(ex);
            }
            finally
            {
                CloseHost(buildHost);
                CloseHost(validationHost);
                CloseHost(xbrlHost);
            }
        }

        private static NetTcpBinding CreateBinding()
        {
            var binding = new NetTcpBinding(SecurityMode.Transport);
            binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.Windows;
            binding.MaxReceivedMessageSize = 16 * 1024 * 1024;
            binding.ReceiveTimeout = TimeSpan.FromMinutes(10);
            binding.SendTimeout = TimeSpan.FromMinutes(10);
            return binding;
        }

        private static ServiceHost CreateHost(object instance, Type contract, string address, NetTcpBinding binding)
        {
            var host = new ServiceHost(instance, new Uri(address));
            host.AddServiceEndpoint(contract, binding, string.Empty);

            var debug = host.Description.Behaviors.Find<ServiceDebugBehavior>();
            if (debug == null)
            {
                debug = new ServiceDebugBehavior();
                host.Description.Behaviors.Add(debug);
            }
            debug.IncludeExceptionDetailInFaults = true;

            var metadata = host.Description.Behaviors.Find<ServiceMetadataBehavior>();
            if (metadata == null)
            {
                metadata = new ServiceMetadataBehavior();
                host.Description.Behaviors.Add(metadata);
            }
            metadata.HttpGetEnabled = false;

            return host;
        }

        private static void CloseHost(ServiceHost host)
        {
            if (host == null) return;
            try
            {
                if (host.State == CommunicationState.Faulted)
                {
                    host.Abort();
                }
                else
                {
                    host.Close();
                }
            }
            catch
            {
                host.Abort();
            }
        }
    }
}
