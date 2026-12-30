// 2026-12-15 14:30 added: 物件基本資料 (_O_OBJECT) - Dapper SQL for BASObjectController
using Dapper;
using Microsoft.Data.SqlClient;

namespace coreERP.Services
{
    public class ObjectRepository
    {
        private readonly IConfiguration _configuration;

        public ObjectRepository(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private SqlConnection Connect()
        {
            string? connectionString = _configuration.GetConnectionString("jserp");
            if (connectionString == null)
            {
                throw new InvalidOperationException("Missing ConnectionStrings:jserp.");
            }
            return new SqlConnection(connectionString);
        }

        // All objects, or only the ones that match the keyword (編號 / 名稱 / 規格)
        // 2026-12-24 11:20 modified: classId = '' -> all classes, else only objects in this class (_O_OBJCLS)
        //                            ClassText = the classes of the object, e.g. "M5,M6"
        public async Task<List<ObjectRow>> List(string classId, string keyword)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT O.OBJECT_ID AS ObjectId, O.OBJECT_NAME AS ObjectName, O.UNIT AS Unit,
            O.DESCRIBE AS Describe, O.IS_STORE AS IsStore, O.IS_COST AS IsCost,
            O.IS_STOP AS IsStop, O.REMARK AS Remark,
            (SELECT STRING_AGG(L.CLASS_ID, ',') WITHIN GROUP (ORDER BY L.CLASS_ID)
               FROM _O_OBJCLS AS L
              WHERE L.OBJECT_ID = O.OBJECT_ID) AS ClassText
            FROM _O_OBJECT AS O
            WHERE (@classId = ''
                    OR EXISTS (SELECT 1 FROM _O_OBJCLS AS L
                               WHERE L.OBJECT_ID = O.OBJECT_ID AND L.CLASS_ID = @classId))
            AND (@keyword = ''
                    OR O.OBJECT_ID   LIKE '%' + @keyword + '%'
                    OR O.OBJECT_NAME LIKE '%' + @keyword + '%'
                    OR O.DESCRIBE    LIKE '%' + @keyword + '%')
            ORDER BY O.OBJECT_ID
            """;
            IEnumerable<ObjectRow> rows = await connection.QueryAsync<ObjectRow>(sql,
                new { classId = classId, keyword = keyword }
            );

            List<ObjectRow> list = rows.ToList();
            // "M5,M6" -> ["M5", "M6"] (used by the checkboxes of the form)
            foreach (ObjectRow row in list)
            {
                if (row.ClassText != null && row.ClassText != "")
                {
                    row.ClassIds = row.ClassText.Split(',').ToList();
                }
            }
            return list;
        }

        // 2026-12-24 11:20 added: all classes of _P_OBJCLS (filter dropdown + form checkboxes)
        public async Task<List<ClassOption>> ClassOptions()
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT CLASS_ID AS ClassId, CLASS_NAME AS ClassName, ISNULL(IS_STOP, 0) AS IsStop
            FROM _P_OBJCLS
            ORDER BY CLASS_ID
            """;
            IEnumerable<ClassOption> rows = await connection.QueryAsync<ClassOption>(sql);
            return rows.ToList();
        }

        // 2026-12-24 11:20 added: how many of these class ids are in _P_OBJCLS
        public async Task<int> CountClasses(List<string> classIds)
        {
            using SqlConnection connection = Connect();
            string sql = "SELECT COUNT(*) FROM _P_OBJCLS WHERE CLASS_ID IN @classIds";
            int count = await connection.ExecuteScalarAsync<int>(sql,
                new { classIds = classIds }
            );
            return count;
        }

        // 2026-12-24 11:20 added: make _O_OBJCLS of this object the same as classIds
        //   1. delete the classes that are not ticked any more
        //   2. add the classes that are ticked now but not in the table yet
        //   (classes that stay ticked are not touched, so their IS_STOP / REMARK are kept)
        private async Task SaveClasses(SqlConnection connection, SqlTransaction transaction,
            string objectId, List<string> classIds)
        {
            string deleteSql = """
            DELETE FROM _O_OBJCLS
            WHERE OBJECT_ID = @objectId AND CLASS_ID NOT IN @classIds
            """;
            await connection.ExecuteAsync(deleteSql,
                new { objectId = objectId, classIds = classIds }, transaction);

            string insertSql = """
            INSERT INTO _O_OBJCLS (OBJECT_ID, CLASS_ID, IS_STOP)
            SELECT @objectId, @classId, 0
            WHERE NOT EXISTS (SELECT 1 FROM _O_OBJCLS
                              WHERE OBJECT_ID = @objectId AND CLASS_ID = @classId)
            """;
            foreach (string classId in classIds)
            {
                await connection.ExecuteAsync(insertSql,
                    new { objectId = objectId, classId = classId }, transaction);
            }
        }

        public async Task<bool> Exists(string objectId)
        {
            using SqlConnection connection = Connect();
            string sql = "SELECT COUNT(*) FROM _O_OBJECT WHERE OBJECT_ID = @objectId";
            int count = await connection.ExecuteScalarAsync<int>(sql,
                new { objectId = objectId }
            );
            return count > 0;
        }

        // 2026-12-24 11:20 modified: also add the classes (_O_OBJCLS), in one transaction
        public async Task Insert(ObjectRow row)
        {
            using SqlConnection connection = Connect();
            await connection.OpenAsync();
            using SqlTransaction transaction = connection.BeginTransaction();

            string sql = """
            INSERT INTO _O_OBJECT
            (OBJECT_ID, OBJECT_NAME, UNIT, DESCRIBE, IS_STORE, IS_COST, IS_STOP, REMARK)
            VALUES
            (@ObjectId, @ObjectName, @Unit, @Describe, @IsStore, @IsCost, @IsStop, @Remark)
            """;
            await connection.ExecuteAsync(sql, row, transaction);
            await SaveClasses(connection, transaction, row.ObjectId, row.ClassIds);

            transaction.Commit();
        }

        // update one object (OBJECT_ID does not change)
        // 2026-12-24 11:20 modified: also save the classes (_O_OBJCLS), in one transaction
        public async Task<bool> Update(ObjectRow row)
        {
            using SqlConnection connection = Connect();
            await connection.OpenAsync();
            using SqlTransaction transaction = connection.BeginTransaction();

            string sql = """
            UPDATE _O_OBJECT SET
            OBJECT_NAME = @ObjectName,
            UNIT = @Unit,
            DESCRIBE = @Describe,
            IS_STORE = @IsStore,
            IS_COST = @IsCost,
            IS_STOP = @IsStop,
            REMARK = @Remark
            WHERE OBJECT_ID = @ObjectId
            """;
            int affected = await connection.ExecuteAsync(sql, row, transaction);
            if (affected == 0)
            {
                transaction.Rollback();
                return false;
            }

            await SaveClasses(connection, transaction, row.ObjectId, row.ClassIds);
            transaction.Commit();
            return true;
        }

        // 2026-12-24 11:20 modified: also delete its classes (_O_OBJCLS)
        public async Task<bool> Delete(string objectId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            DELETE FROM _O_OBJCLS WHERE OBJECT_ID = @objectId;
            DELETE FROM _O_OBJECT WHERE OBJECT_ID = @objectId;
            SELECT @@ROWCOUNT;
            """;
            // @@ROWCOUNT = rows deleted from _O_OBJECT (the last DELETE)
            int affected = await connection.ExecuteScalarAsync<int>(sql, new { objectId = objectId });
            return affected > 0;
        }
    }

    // 2026-12-24 11:20 added: one class of _P_OBJCLS (for the Vue dropdown / checkboxes)
    public class ClassOption
    {
        public string ClassId { get; set; } = "";    // 分類代號
        public string? ClassName { get; set; }       // 分類名稱
        public bool IsStop { get; set; }             // 是否停用
    }

    // One row of _O_OBJECT (also used by the Vue form)
    public class ObjectRow
    {
        public string ObjectId { get; set; } = "";   // 物件編號
        public string? ObjectName { get; set; }      // 物件名稱
        public string? Unit { get; set; }            // 單位
        public string? Describe { get; set; }        // 物件規格
        public bool IsStore { get; set; }            // 是否庫存
        public bool IsCost { get; set; }             // 是否成本
        public bool IsStop { get; set; }             // 是否停用
        public string? Remark { get; set; }          // 備註
        public string? ClassText { get; set; }       // 2026-12-24 11:20 added: 所屬分類 from SQL, e.g. "M5,M6"
        public List<string> ClassIds { get; set; } = new List<string>();   // 2026-12-24 11:20 added: 所屬分類 (form checkboxes)
    }
}
