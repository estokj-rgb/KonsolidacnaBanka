using Gradient.OCR.FreeText;
using GScanEnterprise.ViewModelSupport;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Gradient.GScan.Konsolidacna.DB.Lookups.Server
{
    internal static class DBSupport
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr GetStdHandle(int nStdHandle);

        const int STD_OUTPUT_HANDLE = -11;

        static Hashtable convertTable = null;
        internal static bool ConsoleApplication { get; set; }

        static DBSupport()
        {
            IntPtr iStdOut = GetStdHandle(STD_OUTPUT_HANDLE);

            if (iStdOut != IntPtr.Zero)
            {
                ConsoleApplication = true;
                Console.WriteLine("Console output mode ON");
            }
        }

        internal static List<KeyValuePair<string, Dictionary<string, string>>> ReadStringTable(string tableName, string keyColumnName, int top, List<string> columnNames, string oleDbConnectString, string whereCommand)
        {
            List<KeyValuePair<string, Dictionary<string, string>>> ret = new List<KeyValuePair<string, Dictionary<string, string>>>();

            using (OleDbConnection connection = new OleDbConnection(oleDbConnectString))
            {
                connection.Open();

                using (OleDbCommand command = new OleDbCommand(
                    CreateSelectString(ModifyInjectionCharacters(keyColumnName), ModifyInjectionCharacters(columnNames), ModifyInjectionCharacters(tableName), top, ModifyInjectionCharacters(whereCommand)), connection))
                {
                    command.CommandTimeout = 60;

                    using (OleDbDataReader reader = command.ExecuteReader())
                    {
                        if (reader.HasRows)
                        {
                            while (reader.Read())
                            {
                                Dictionary<string, string> columnsData = new Dictionary<string, string>();

                                foreach (var colName in columnNames)
                                {
                                    string tempColName = colName.Trim(new char[] { '[', ']' });

                                    object val = reader[tempColName];

                                    if (val != null)
                                    {
                                        if (val is DateTime)
                                        {
                                            columnsData.Add(tempColName, ((DateTime)val).ToString("s"));
                                        }
                                        else
                                        {
                                            if (val.ToString().ToUpper() == "NULL" || val.ToString() == "?")
                                            {
                                                columnsData.Add(tempColName, string.Empty);
                                            }
                                            else
                                            {
                                                columnsData.Add(tempColName, val.ToString().Trim());
                                            }
                                        }
                                    }
                                    else
                                    {
                                        columnsData.Add(tempColName, string.Empty);
                                    }
                                }

                                KeyValuePair<string, Dictionary<string, string>> newItem =
                                    new KeyValuePair<string, Dictionary<string, string>>(reader[keyColumnName.Trim(new char[] { '[', ']' })].ToString().Trim(), columnsData);

                                ret.Add(newItem);
                            }
                        }
                    }
                }
            }

            return ret;
        }

        internal static List<KeyValuePair<string, Dictionary<string, string>>> ReadStringTable(string tableName, string keyColumnName, int top, string staticColumnNames, List<string> columnNames, string oleDbConnectString, string whereCommand)
        {
            List<KeyValuePair<string, Dictionary<string, string>>> ret = new List<KeyValuePair<string, Dictionary<string, string>>>();

            using (OleDbConnection connection = new OleDbConnection(oleDbConnectString))
            {
                connection.Open();

                using (OleDbCommand command = new OleDbCommand(
                    CreateSelectString(ModifyInjectionCharacters(keyColumnName), ModifyInjectionCharacters(staticColumnNames), ModifyInjectionCharacters(tableName), top, ModifyInjectionCharacters(whereCommand)), connection))
                {
                    command.CommandTimeout = 60;

                    using (OleDbDataReader reader = command.ExecuteReader())
                    {
                        if (reader.HasRows)
                        {
                            while (reader.Read())
                            {
                                Dictionary<string, string> columnsData = new Dictionary<string, string>();

                                foreach (var colName in columnNames)
                                {
                                    string tempColName = colName.Trim(new char[] { '[', ']' });

                                    object val = reader[tempColName];

                                    if (val != null)
                                    {
                                        if (val is DateTime)
                                        {
                                            columnsData.Add(tempColName, ((DateTime)val).ToString("s"));
                                        }
                                        else
                                        {
                                            if (val.ToString().ToUpper() == "NULL" || val.ToString() == "?")
                                            {
                                                columnsData.Add(tempColName, string.Empty);
                                            }
                                            else
                                            {
                                                columnsData.Add(tempColName, val.ToString().Trim());
                                            }
                                        }
                                    }
                                    else
                                    {
                                        columnsData.Add(tempColName, string.Empty);
                                    }
                                }

                                KeyValuePair<string, Dictionary<string, string>> newItem =
                                    new KeyValuePair<string, Dictionary<string, string>>(reader[keyColumnName.Trim(new char[] { '[', ']' })].ToString().Trim(), columnsData);

                                ret.Add(newItem);
                            }
                        }
                    }
                }
            }

            return ret;
        }

        internal static List<string> ModifyInjectionCharacters(List<string> columnNames)
        {
            for (int i = 0; i < columnNames.Count; i++)
            {
                columnNames[i] = ModifyInjectionCharacters(columnNames[i]);
            }

            return columnNames;
        }

        internal static string ModifyInjectionCharacters(string keyColumnName)
        {
            string temp = keyColumnName;
            temp = temp.Replace(";", "_");
            temp = temp.Replace("--", " ");
            temp = temp.Replace("*/", " ");
            temp = temp.Replace("/*", " ");
            temp = temp.Replace("@@", " ");

            return temp;
        }

        internal static string CreateSelectString(string keyColumnName, List<string> columns, string tableName, int top, string whereCommand)
        {
            string values = string.Empty;

            foreach (var col in columns)
            {
                if (string.IsNullOrEmpty(values))
                {
                    values = col;
                }
                else
                {
                    values = values + ", " + col;
                }
            }

            string where = string.Empty;

            if (!string.IsNullOrEmpty(whereCommand))
            {
                where = string.Format(" WHERE {0}", whereCommand);
            }

            return string.Format("SELECT {0} {1} From {2} {3}",
                top > 0 ? string.Format("TOP {0}", top) : string.Empty,
                //(keyColumnName == null) ? string.Empty : keyColumnName,
                values,
                (tableName == null) ? string.Empty : tableName,
                where);
        }

        internal static string CreateSelectString(string keyColumnName, string staticColumnNames, string tableName, int top, string whereCommand)
        {
            string where = string.Empty;

            if (!string.IsNullOrEmpty(whereCommand))
            {
                where = string.Format(" WHERE {0}", whereCommand);
            }

            return string.Format("SELECT {0} {1} From {2} {3}",
                top > 0 ? string.Format("TOP {0}", top) : string.Empty,
                //(keyColumnName == null) ? string.Empty : keyColumnName,
                staticColumnNames,
                (tableName == null) ? string.Empty : tableName,
                where);
        }

        static internal Dictionary<string, string> CreateSearchDB(
            List<KeyValuePair<string, Dictionary<string, string>>> dbTable,
            List<KeyValuePair<string, Dictionary<string, string>>> dbTableIgnoreWords,
            string searchColumnName,
            string searchColumnNameIgnoreDB,
            bool ignoreSpace)
        {
            Dictionary<string, string> vyhladavanie = new Dictionary<string, string>();

            foreach (var item in dbTable)
            {
                string id = item.Key;

                string text = item.Value[searchColumnName].ToLower().Trim();

                text = TextSupport.RemoveDiacritics(text, false);

                foreach (var word in dbTableIgnoreWords)
                {
                    text = text.Replace(word.Value[searchColumnNameIgnoreDB].ToLower(), " ");
                }

                text = text.Replace(".", " ").Replace(",", " ");

                if (!ignoreSpace)
                {
                    int len = text.Length;
                    text = text.Replace("  ", " ");

                    while (len != text.Length)
                    {
                        len = text.Length;
                        text = text.Replace("  ", " ");
                    }
                }
                else
                {
                    text = text.Replace(" ", "");
                }

                if (string.IsNullOrEmpty(text.Trim()))
                {
                    continue;
                }

                if (!vyhladavanie.ContainsKey(item.Key))
                {
                    vyhladavanie.Add(item.Key, text.Trim());
                }
            }

            return vyhladavanie;
        }

        static internal Dictionary<string, string> CreateSearchDB(
            List<KeyValuePair<string, Dictionary<string, string>>> dbTable,
            List<KeyValuePair<string, Dictionary<string, string>>> dbTableIgnoreWords,
            string searchColumnName1,
            string searchColumnName2,
            string searchColumnNameIgnoreDB,
            bool ignoreSpace)
        {
            Dictionary<string, string> vyhladavanie = new Dictionary<string, string>();

            foreach (var item in dbTable)
            {
                string id = item.Key;

                string text1 = item.Value[searchColumnName1].ToLower().Trim();
                string text2 = item.Value[searchColumnName2].ToLower().Trim();

                text1 = TextSupport.RemoveDiacritics(text1, false);
                text2 = TextSupport.RemoveDiacritics(text2, false);

                string text = string.Format("{0} {1}", text1, text2).Trim();

                foreach (var word in dbTableIgnoreWords)
                {
                    text = text.Replace(word.Value[searchColumnNameIgnoreDB].ToLower(), " ");
                }

                text = text.Replace(".", " ").Replace(",", " ");

                if (!ignoreSpace)
                {
                    int len = text.Length;
                    text = text.Replace("  ", " ");

                    while (len != text.Length)
                    {
                        len = text.Length;
                        text = text.Replace("  ", " ");
                    }
                }
                else
                {
                    text = text.Replace(" ", "");
                }

                if (string.IsNullOrEmpty(text.Trim()))
                {
                    continue;
                }

                if (!vyhladavanie.ContainsKey(item.Key))
                {
                    vyhladavanie.Add(item.Key, text.Trim());
                }
            }

            return vyhladavanie;
        }

        private static void CreateConvertTable()
        {
            convertTable = new Hashtable();

            convertTable.Add('A', (string)"10");
            convertTable.Add('B', (string)"11");
            convertTable.Add('C', (string)"12");
            convertTable.Add('D', (string)"13");
            convertTable.Add('E', (string)"14");
            convertTable.Add('F', (string)"15");
            convertTable.Add('G', (string)"16");
            convertTable.Add('H', (string)"17");

            convertTable.Add('I', (string)"18");
            convertTable.Add('J', (string)"19");
            convertTable.Add('K', (string)"20");
            convertTable.Add('L', (string)"21");
            convertTable.Add('M', (string)"22");
            convertTable.Add('N', (string)"23");
            convertTable.Add('O', (string)"24");
            convertTable.Add('P', (string)"25");

            convertTable.Add('Q', (string)"26");
            convertTable.Add('R', (string)"27");
            convertTable.Add('S', (string)"28");
            convertTable.Add('T', (string)"29");
            convertTable.Add('U', (string)"30");
            convertTable.Add('V', (string)"31");
            convertTable.Add('W', (string)"32");
            convertTable.Add('X', (string)"33");

            convertTable.Add('Y', (string)"34");
            convertTable.Add('Z', (string)"35");
        }

        internal static bool CheckSKKandCZKBankCodeFormat(string bankCode)
        {
            try
            {
                Regex regex = new Regex("[0-9]{4}");

                System.Text.RegularExpressions.Match m = regex.Match(bankCode);

                if (!m.Success || m.Value != bankCode)
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }

            return true;
        }

        internal static string GenerateSKK_IBANNumber(string accountNumber, string bankCode)
        {
            if (convertTable == null)
                CreateConvertTable();

            if (!CheckSKKandCZKAccountNumberFormat(accountNumber))
            {
                return null;
            }

            if (!CheckSKKandCZKBankCodeFormat(bankCode))
            {
                return null;
            }

            string accountNumberWithBankCode = "";
            string[] parts = accountNumber.Split('-');
            if (parts.Length < 0 && parts.Length > 2)
            {
                return null;
            }

            if (parts.Length == 1)
            {
                while (parts[0].Length < 16)
                {
                    parts[0] = '0' + parts[0];
                }

                accountNumberWithBankCode = bankCode + parts[0];
            }

            if (parts.Length == 2)
            {
                while (parts[0].Length < 6)
                {
                    parts[0] = '0' + parts[0];
                }

                while (parts[1].Length < 10)
                {
                    parts[1] = '0' + parts[1];
                }

                accountNumberWithBankCode = bankCode + parts[0] + parts[1];
            }

            string convertedIban = accountNumberWithBankCode + "282000";

            long mod = 0;
            string part = "";

            while (convertedIban.Length > 10)
            {
                part = convertedIban.Substring(0, 10);
                mod = long.Parse(part) % 97;
                if (mod == 0)
                    convertedIban = convertedIban.Substring(10);
                else
                    convertedIban = mod.ToString() + convertedIban.Substring(10);
            }

            mod = long.Parse(convertedIban) % 97;

            string rest = (98 - mod).ToString();
            while (rest.Length < 2)
            {
                rest = '0' + rest;
            }

            string iban = "SK" + rest + accountNumberWithBankCode;

            return iban;
        }

        internal static bool CheckSKKandCZKAccountNumberFormat(string accountNumber)
        {
            try
            {
                Regex regex = new Regex("[0-9]{1,6}[\\-][0-9]{2,10}|[0-9]{16}|[0-9]{2,10}");

                System.Text.RegularExpressions.Match m = regex.Match(accountNumber);

                if (!m.Success || m.Value != accountNumber)
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }

            return true;
        }

        internal static void LogError(Exception ex, int id)
        {
            if (ConsoleApplication)
            {
                Console.WriteLine(ex.ToString());
            }

            if (!System.Diagnostics.EventLog.SourceExists("DBLookupService"))
            {
                System.Diagnostics.EventLog.CreateEventSource("DBLookupService", "Application");
            }

            if (ex.ToString().Length > 30000)
            {
                System.Diagnostics.EventLog.WriteEntry("DBLookupService", ex.ToString().Substring(0, 30000), System.Diagnostics.EventLogEntryType.Error, id);
            }
            else
            {
                System.Diagnostics.EventLog.WriteEntry("DBLookupService", ex.ToString(), System.Diagnostics.EventLogEntryType.Error, id);

            }
        }

        internal static void LogInfo(string infoString, int id)
        {
            if (ConsoleApplication)
            {
                Console.WriteLine(infoString);
            }

            if (!System.Diagnostics.EventLog.SourceExists("DBLookupService"))
            {
                System.Diagnostics.EventLog.CreateEventSource("DBLookupService", "Application");
            }

            if (infoString.Length > 30000)
            {
                System.Diagnostics.EventLog.WriteEntry("DBLookupService", infoString.Substring(0, 30000), System.Diagnostics.EventLogEntryType.Information, id);
            }
            else
            {
                System.Diagnostics.EventLog.WriteEntry("DBLookupService", infoString, System.Diagnostics.EventLogEntryType.Information, id);

            }
        }

        internal static Dictionary<string, string> AdvanceFindDBRowById(
            string itemTextToSearch,
            string columnId,
            List<KeyValuePair<string, Dictionary<string, string>>> mainTable,
            List<KeyValuePair<string, Dictionary<string, string>>> ignoreWordsTable,
            Dictionary<string, string> mainSearchTable,
            Dictionary<string, string> reverseTableNoSpaces,
            Dictionary<string, string> reverseTableNoSpacesReversed,
            int minWordsToFind,
            int minWordLength,
            ref List<KeyValuePair<Dictionary<string, string>, int>> allAlternatives,
            bool exactly)
        {
            Dictionary<string, string> row = FindDBRowByText(itemTextToSearch, columnId, mainTable, mainSearchTable, ignoreWordsTable, false, minWordsToFind, minWordLength, ref allAlternatives, exactly);

            if (row == null)
            {
                row = FindDBRowByText(itemTextToSearch, columnId, mainTable, reverseTableNoSpaces, ignoreWordsTable, true, 1, minWordLength, ref allAlternatives, exactly);

                if (row == null)
                {
                    row = FindDBRowByText(itemTextToSearch, columnId, mainTable, reverseTableNoSpacesReversed, ignoreWordsTable, true, 1, minWordLength, ref allAlternatives, exactly);
                }
            }

            return row;
        }

        internal static Dictionary<string, string> FindDBRowByText(string itemTextToSearch, string columnIDName, List<KeyValuePair<string, Dictionary<string, string>>> mainTable, Dictionary<string, string> searchDB, List<KeyValuePair<string, Dictionary<string, string>>> ignoreWordsTable, bool ignoreSpace, int minWordsToFind, int minWordLength, ref List<KeyValuePair<Dictionary<string, string>, int>> allAlternatives, bool exactly)
        {
            Dictionary<string, int> tempAlternatives = new Dictionary<string, int>();

            Dictionary<string, string> row = GetTableRowById(
                                FindDBValueByText(itemTextToSearch, searchDB, ignoreWordsTable, ignoreSpace, minWordsToFind, minWordLength, ref tempAlternatives, exactly),
                                mainTable);

            ////// TODO //////

            List<string> existingKeys = new List<string>();

            if( row != null && !string.IsNullOrEmpty(row[columnIDName]) )
            {
                existingKeys.Add(row[columnIDName]);
            }

            Dictionary<Dictionary<string, string>, int> tmpAlts = new Dictionary<Dictionary<string, string>, int>();

            foreach (var id in tempAlternatives.Keys)
            {
                Dictionary<string, string> rowNext = GetTableRowById(id, mainTable);

                if( rowNext == null || string.IsNullOrEmpty(rowNext[columnIDName]))
                {
                    continue;
                }

                string rowId = rowNext[columnIDName];

                if( existingKeys.Contains(rowId))
                {
                    continue;
                }

                existingKeys.Add(rowId);

                tmpAlts.Add(rowNext, tempAlternatives[id]);
            }

            if (tmpAlts.Count > 0)
            {
                allAlternatives = tmpAlts.OrderBy(item => item.Value).ToList();
            }

            allAlternatives.Insert(0, new KeyValuePair<Dictionary<string, string>, int>(row, 0));

            //toSort = toSort.OrderBy(item => item.Value).ToList();

            return row;
        }

        private static Dictionary<string, string> GetTableRowById(string id, List<KeyValuePair<string, Dictionary<string, string>>> table)
        {
            if (!string.IsNullOrEmpty(id))
            {
                foreach (var row in table)
                {
                    if (row.Key == id)
                    {
                        return row.Value;
                    }
                }
            }

            return null;
        }
        internal static string FindDBValueByText(string itemTextToSearch, Dictionary<string, string> searchDB, List<KeyValuePair<string, Dictionary<string, string>>> ignoreWordsTable, bool ignoreSpace, int minWordsToFind, int minWordLength, ref Dictionary<string, int> allAlternatives, bool exactly)
        {
            Dictionary<string, int> alternatives = new Dictionary<string, int>();
            int maxCount = 0;
            int minDiff = int.MaxValue;

            string searchedKey = string.Empty;

            string textToSearch = TextSupport.RemoveDiacritics(itemTextToSearch.ToLower().Trim(), false);
            string text = textToSearch;

            //foreach (var word in ignoreWordsTable)
            //{
            //    text = text.Replace(word.Key.ToLower(), " ");
            //}

            text = text.Replace(".", " ").Replace(",", " ");

            //if (!ignoreSpace)
            {
                int len = text.Length;
                text = text.Replace("  ", " ");

                while (len != text.Length)
                {
                    len = text.Length;
                    text = text.Replace("  ", " ");
                }
            }

            text = TextSupport.RemoveDiacritics(text, false);

            List<string> words = new List<string>(text.Trim().Split(' '));

            for (int i = words.Count - 1; i >= 0; i--)
            {
                foreach (var word in ignoreWordsTable)
                {
                    if (word.Key.Replace(',', '.').Trim('.') == words[i])
                    {
                        words.RemoveAt(i);
                        break;
                    }
                }
            }

            if (ignoreSpace)
            {
                string tempWord = string.Empty;

                foreach (var word in words)
                {
                    tempWord += word;
                }

                words.Clear();
                words.Add(tempWord);
            }

            if (allAlternatives == null)
            {
                allAlternatives = new Dictionary<string, int>();
            }

            foreach (var dbAlt in searchDB)
            {
                int countOfWords = 0;
                int diffOfWords = 0;

                List<string> phraseWords = new List<string>(dbAlt.Value.Split(' '));

                //string[] parts = textToSearch.Split(' ');

                foreach (var word in words)
                {
                    int maxDiff = 3;

                    if (word.Length < minWordLength)
                    {
                        continue;
                    }
                    if (!exactly)
                    {
                        if (ignoreSpace && word.Length > 8)
                        {
                            maxDiff = 4;
                        }

                        if (ignoreSpace && word.Length > 10)
                        {
                            maxDiff = 5;
                        }

                        if (ignoreSpace && word.Length > 12)
                        {
                            maxDiff = 6;
                        }
                    }
                    else
                    {
                        maxDiff = 2;

                        if (ignoreSpace && word.Length > 8)
                        {
                            maxDiff = 3;
                        }

                        if (ignoreSpace && word.Length > 10)
                        {
                            maxDiff = 3;
                        }

                        if (ignoreSpace && word.Length > 12)
                        {
                            maxDiff = 4;
                        }
                    }

                    string wordToRemove = string.Empty;

                    foreach (var phraseWord in phraseWords)
                    {
                        if (phraseWord.Length < minWordLength)
                        {
                            continue;
                        }

                        int diff = int.MaxValue;

                        try
                        {
                            diff = PhrasesBrowser.CheckStringDifference(word, phraseWord, maxDiff);
                        }
                        catch(Exception ex)
                        {
                            //throw new Exception("word: " + word + ", phraseWord: " + phraseWord + ", maxDiff: " + maxDiff.ToString(), ex);
                        }

                        if (diff >= 0 && diff <= maxDiff && diff <= Math.Ceiling(word.Length / 2.0) && diff <= Math.Ceiling(phraseWord.Length / 2.0))
                        {
                            countOfWords++;
                            diffOfWords += diff;

                            wordToRemove = phraseWord;

                            break;
                        }
                    }

                    phraseWords.Remove(wordToRemove);

                    if (countOfWords >= 2 || (countOfWords > 0 && ignoreSpace))
                    {
                        if (diffOfWords < maxDiff && !allAlternatives.ContainsKey(dbAlt.Key))
                        {
                            allAlternatives.Add(dbAlt.Key, diffOfWords);

                            if (allAlternatives.Count > 100)
                            {
                                break;
                            }
                        }

                        if (maxCount < countOfWords || (maxCount == countOfWords && minDiff > diffOfWords))
                        {
                            maxCount = countOfWords;
                            minDiff = diffOfWords; 

                            searchedKey = dbAlt.Key;
                        }
                    }
                }

                if (allAlternatives.Count > 100)
                {
                    break;
                }
            }

            if (!string.IsNullOrEmpty(searchedKey) && (double)minDiff / (double)textToSearch.Length <= 0.4)
            {
                return searchedKey;
            }            

            return string.Empty;
        }
    }
}
