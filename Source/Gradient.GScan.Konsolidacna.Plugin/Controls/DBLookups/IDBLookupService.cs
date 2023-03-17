using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.ServiceModel;
using System.Text;

namespace Gradient.GScan.Konsolidacna.Plugin.DBLookups
{
    [ServiceContract]
    public interface IDBLookupService
    {
        [OperationContract]
        List<DataRow> ReadStringTable(string tableName, string keyColumnName, int top, List<string> columnNames, string whereCommand);

        [OperationContract]
        List<DataRow> AdvanceFind(string searchText, SearchTypeAdvanceFind searchType);

        [OperationContract]
        List<DataRow> AdvanceFindWithMaxCount(string searchText, SearchTypeAdvanceFind searchType, int maxCount);

        [OperationContract]
        string GetDbRowIdByText(List<DataRow> tableData, string searchColumnName, string textToFind);

        [OperationContract]
        string GetPartnerIdByIBAN(string iban);

        [OperationContract]
        List<string> GetPartnerIdaBySubIBAN(string subIban);

        [OperationContract]
        List<DataRow> GetAllData(SearchTypeGetAll searchType);

        [OperationContract]
        DataRow GetPovinnyByID(string povinnyID);
    }
}
