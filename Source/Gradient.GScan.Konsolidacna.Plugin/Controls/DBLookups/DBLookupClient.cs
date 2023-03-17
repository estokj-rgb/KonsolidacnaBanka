using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.ServiceModel;

namespace Gradient.GScan.Konsolidacna.Plugin.DBLookups
{
    public class DBLookupClient : System.ServiceModel.ClientBase<IDBLookupService>, IDBLookupService
    {
        public static Uri GetServerUri(string serverNameAndPort)
        {
            if( string.IsNullOrEmpty(serverNameAndPort))
            {
                throw new ArgumentException("Is null or empty!", "serverNameAndPort");
            }

            string []parts = serverNameAndPort.Split(':');
            string server = string.Empty;
            string port = string.Empty;
            
            if( parts.Length == 2 )
            {
                server = parts[0].Trim();
                port = parts[1].Trim();
            }
            else
            {
                server = parts[0].Trim();
                port = "8897";
            }

            return new Uri(string.Format("net.tcp://{0}:{1}/DBLookups", server, port));
        }

        public DBLookupClient()
        {
        }

        public DBLookupClient(System.ServiceModel.Channels.Binding binding, System.ServiceModel.EndpointAddress remoteAddress) : 
            base(binding, remoteAddress)
        {
        }

        public static DBLookupClient CreateClient(Uri uri, TimeSpan timeOut, int maxBufferSize, int maxBufferPoolSize, System.Net.NetworkCredential networkCredential)
        {
            EndpointAddress address = null;

            if (networkCredential != null)
            {
                address = new EndpointAddress(uri, EndpointIdentity.CreateSpnIdentity("KonsolDBLookupClient"));
            }
            else
            {
                address = new EndpointAddress(uri, EndpointIdentity.CreateDnsIdentity(Environment.MachineName));
            }

            NetTcpBinding binding = new NetTcpBinding(SecurityMode.Transport);
            binding.Name = "configuration-netTcp-windows-DBLookupClient";
            binding.TransferMode = TransferMode.Buffered;
            binding.Security.Mode = SecurityMode.Transport;
            binding.Security.Transport.ClientCredentialType = TcpClientCredentialType.Windows;
            binding.Security.Transport.ProtectionLevel = System.Net.Security.ProtectionLevel.EncryptAndSign;

            binding.MaxBufferSize = maxBufferSize * 2;
            binding.MaxReceivedMessageSize = maxBufferSize * 2;
            binding.ReceiveTimeout = timeOut;
            binding.SendTimeout = timeOut;
            binding.OpenTimeout = new TimeSpan(0, 1, 0);
            binding.CloseTimeout = new TimeSpan(0, 1, 0);
            binding.MaxBufferPoolSize = maxBufferPoolSize * 4;

            DBLookupClient newClient = new DBLookupClient(binding, address);


            if (networkCredential != null)
            {
                //newClient.ClientCredentials.UserName.UserName = networkCredential.UserName;
                //newClient.ClientCredentials.UserName.Password = networkCredential.Password;

                newClient.ClientCredentials.Windows.AllowedImpersonationLevel = System.Security.Principal.TokenImpersonationLevel.Identification;
                newClient.ClientCredentials.Windows.ClientCredential.Domain = networkCredential.Domain;
                newClient.ClientCredentials.Windows.ClientCredential.UserName = networkCredential.UserName;
                newClient.ClientCredentials.Windows.ClientCredential.Password = networkCredential.Password;
            }

            return newClient;
        }

        public static DBLookupClient CreateClient(Uri uri, TimeSpan timeOut, int maxBufferSize, int maxBufferPoolSize)
        {
            return CreateClient(uri, timeOut, maxBufferSize, maxBufferPoolSize, null);
        }

        public List<Plugin.DBLookups.DataRow> ReadStringTable(string tableName, string keyColumnName, int top, List<string> columnNames, string whereCommand)
        {
            return base.Channel.ReadStringTable(tableName, keyColumnName, top, columnNames, whereCommand);
        }

        public List<Plugin.DBLookups.DataRow> AdvanceFind(string searchText, SearchTypeAdvanceFind searchType)
        {
            return base.Channel.AdvanceFind(searchText, searchType);
        }

        public List<Plugin.DBLookups.DataRow> AdvanceFindWithMaxCount(string searchText, SearchTypeAdvanceFind searchType, int maxCount)
        {
            return base.Channel.AdvanceFindWithMaxCount(searchText, searchType, maxCount);
        }

        public string GetDbRowIdByText(List<DataRow> tableData, string searchColumnName, string textToFind)
        {
            return base.Channel.GetDbRowIdByText(tableData, searchColumnName, textToFind);
        }

        public string GetPartnerIdByIBAN(string iban)
        {
            return base.Channel.GetPartnerIdByIBAN(iban);
        }
        public List<string> GetPartnerIdaBySubIBAN(string subIban)
        {
            return base.Channel.GetPartnerIdaBySubIBAN(subIban);
        }

        public List<DataRow> GetAllData(SearchTypeGetAll searchType)
        {
            return base.Channel.GetAllData(searchType);
        }
        public DataRow GetPovinnyByID(string povinnyID)
        {
            return base.Channel.GetPovinnyByID(povinnyID);
        }
    }
}
