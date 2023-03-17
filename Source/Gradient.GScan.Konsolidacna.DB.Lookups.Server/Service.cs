using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.ServiceModel;
using System.Text;
using System.IO;
using System.Collections;
using System.Threading;
using System.Security.Principal;
using System.Xml;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Data.SqlClient;
using System.Data;
using Gradient.GScan.Konsolidacna.Plugin.DBLookups;

namespace Gradient.GScan.Konsolidacna.DB.Lookups.Server
{
    // NOTE: You can use the "Rename" command on the "Refactor" menu to change the class name "Service1" in both code and config file together.
    [ServiceBehavior(
    ConcurrencyMode = ConcurrencyMode.Multiple,
    UseSynchronizationContext = true,
    InstanceContextMode = InstanceContextMode.PerCall, IncludeExceptionDetailInFaults = true)]
    public class Service : IDBLookupService
    {
        public List<Plugin.DBLookups.DataRow> ReadStringTable(string tableName, string keyColumnName, int top, List<string> columnNames, string whereCommand)
        {
            List<Plugin.DBLookups.DataRow> rows = new List<Plugin.DBLookups.DataRow>();

            List<KeyValuePair<string, Dictionary<string, string>>> tableTemp = DBSupport.ReadStringTable(tableName, keyColumnName, top, columnNames, LoadStaticValues.OleDBConnectionString, whereCommand);

            foreach (var item in tableTemp)
            {
                Plugin.DBLookups.DataRow row = new Plugin.DBLookups.DataRow();
                row.ID = item.Key;

                foreach (var columnName in item.Value.Keys)
                {
                    row.Columns.Add(columnName);
                    row.Cells.Add(item.Value[columnName]);
                }

                rows.Add(row);
            }

            return rows;
        }

        public List<Plugin.DBLookups.DataRow> AdvanceFind(string searchText, SearchTypeAdvanceFind searchType)
        {
            try
            {
                List<Plugin.DBLookups.DataRow> ret = LoadStaticValues.AdvanceFind(searchText, searchType);

                if (ret == null)
                {
                    return null;
                }

                return ret.
                    GetRange(
                        0,
                        Math.Min(ret.Count, 30));
            }
            catch (Exception ex)
            {
                throw new FaultException(ex.ToString());
            }
        }

        public List<Plugin.DBLookups.DataRow> AdvanceFindWithMaxCount(string searchText, SearchTypeAdvanceFind searchType, int maxCount)
        {
            try
            {
                List<Plugin.DBLookups.DataRow> ret = LoadStaticValues.AdvanceFind(searchText, searchType);

                if (ret == null)
                {
                    return null;
                }

                return ret.
                    GetRange(
                        0,
                        Math.Min(ret.Count, maxCount));
            }
            catch (Exception ex)
            {
                throw new FaultException(ex.ToString());
            }
        }

        public string GetDbRowIdByText(List<Plugin.DBLookups.DataRow> tableData, string searchColumnName, string textToFind)
        {
            Dictionary<Dictionary<string, string>, int> allAlternatives = new Dictionary<Dictionary<string, string>, int>();

            string ret = LoadStaticValues.GetDbRowIdByText(tableData, searchColumnName, textToFind, ref allAlternatives);

            return ret;
        }

        public string GetPartnerIdByIBAN(string iban)
        {
            return LoadStaticValues.GetPartnerIdByIBAN(iban);
        }

        public List<string> GetPartnerIdaBySubIBAN(string subIban)
        {
            return LoadStaticValues.GetPartnerIdaBySubIBAN(subIban);
        }

        public List<Plugin.DBLookups.DataRow> GetAllData(SearchTypeGetAll searchType)
        {
            return LoadStaticValues.GetAllData(searchType);
        }

        public Plugin.DBLookups.DataRow GetPovinnyByID(string povinnyID)
        {
            return LoadStaticValues.GetPovinnyByID(povinnyID);
        }
    }
}
