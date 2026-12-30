// 2026-12-24 18:00 added: 表單物件分類設定 (_P_FORMCLS) - Dapper SQL for BSSFormClassController
//   Which 物件分類 (_P_OBJCLS) a form (SYS_PROGRAM.FORM_ID) can use.
//   A form with no rows in _P_FORMCLS can use ALL classes.
//   Also used by the documents (e.g. MASPurchaseController) for the 物件分類 dropdown + check.
using Dapper;
using Microsoft.Data.SqlClient;

namespace coreERP.Services
{
    public class FormClassRepository
    {
        private readonly IConfiguration _configuration;

        public FormClassRepository(IConfiguration configuration)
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

        // ---------- the setting page ----------

        // Programs (SYS_PROGRAM rows that have a controller = real pages, not menu folders)
        // + their classes, e.g. ClassText = 'G1,M1,M2,M6' ('' = all classes)
        public async Task<List<FormClassRow>> List(string keyword)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT S.FORM_ID AS FormId, S.FORM_CAPTION AS FormCaption, S.PARENT_ID AS ParentId,
                   ISNULL((SELECT STRING_AGG(F.CLASS_ID, ',') WITHIN GROUP (ORDER BY F.CLASS_ID)
                           FROM _P_FORMCLS AS F
                           WHERE F.FORM_ID = S.FORM_ID AND ISNULL(F.IS_STOP, 0) = 0), '') AS ClassText
            FROM SYS_PROGRAM AS S
            WHERE ISNULL(S.CONTROLLER_NAME, '') <> ''
              AND (@keyword = ''
                    OR S.FORM_ID      LIKE '%' + @keyword + '%'
                    OR S.FORM_CAPTION LIKE '%' + @keyword + '%')
            ORDER BY S.FORM_ID
            """;
            IEnumerable<FormClassRow> rows = await connection.QueryAsync<FormClassRow>(sql,
                new { keyword = keyword });

            // 2026-12-29 10:10 added: the classes of all forms + their 傳票類型 (FUN_ID)
            string sqlClass = """
            SELECT FORM_ID AS FormId, CLASS_ID AS ClassId,
                   ISNULL(FUN_ID, '') AS FunId, ISNULL(FUN_ID_BACK, '') AS FunIdBack
            FROM _P_FORMCLS
            WHERE ISNULL(IS_STOP, 0) = 0
            ORDER BY FORM_ID, CLASS_ID
            """;
            IEnumerable<FormClassItem> items = await connection.QueryAsync<FormClassItem>(sqlClass);

            // 'G1,M1' -> ["G1", "M1"]
            List<FormClassRow> list = rows.ToList();
            foreach (FormClassRow row in list)
            {
                if (row.ClassText == "")
                {
                    row.ClassIds = new List<string>();
                }
                else
                {
                    row.ClassIds = row.ClassText.Split(',').ToList();
                }
                // 2026-12-29 10:10 added
                row.Classes = items.Where(item => item.FormId == row.FormId).ToList();
            }
            return list;
        }

        // 2026-12-29 10:10 added: all 傳票類型 of A_FUNCTION_IDEN
        // (stopped ones too, the page only shows a stopped one when it is already set)
        public async Task<List<FunOption>> AllFuns()
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT FUN_ID AS FunId, NAME AS FunName, ISNULL(IS_ENABLE, 0) AS IsEnable
            FROM A_FUNCTION_IDEN
            WHERE COMPANY_ID = 'A' AND CYCLE_ID = '{DEFAULT}'
            ORDER BY FUN_ID
            """;
            IEnumerable<FunOption> rows = await connection.QueryAsync<FunOption>(sql);
            return rows.ToList();
        }

        // 2026-12-29 10:10 added: the 傳票類型 of a document (form + 物件分類).
        //   isBack = true -> 退貨 (FUN_ID_BACK), false -> 出貨 / 進貨 (FUN_ID)
        //   Return "" when it is not set, or the 傳票類型 is stopped.
        public async Task<string> GetFunId(string formId, string classId, bool isBack)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT I.FUN_ID
            FROM _P_FORMCLS AS F
            JOIN A_FUNCTION_IDEN AS I
              ON I.FUN_ID = CASE WHEN @isBack = 1 THEN F.FUN_ID_BACK ELSE F.FUN_ID END
            WHERE F.FORM_ID = @formId AND F.CLASS_ID = @classId AND ISNULL(F.IS_STOP, 0) = 0
              AND I.COMPANY_ID = 'A' AND I.CYCLE_ID = '{DEFAULT}' AND I.IS_ENABLE = 1
            """;
            string? funId = await connection.QueryFirstOrDefaultAsync<string?>(sql,
                new { formId = formId, classId = classId, isBack = isBack });
            return funId ?? "";
        }

        // All classes of _P_OBJCLS (stopped ones too, the page shows "(停用)")
        public async Task<List<ClassOption>> AllClasses()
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

        // Is this a real program (SYS_PROGRAM with a controller)
        public async Task<bool> FormExists(string formId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT COUNT(*) FROM SYS_PROGRAM
            WHERE FORM_ID = @formId AND ISNULL(CONTROLLER_NAME, '') <> ''
            """;
            int count = await connection.ExecuteScalarAsync<int>(sql, new { formId = formId });
            return count > 0;
        }

        // How many of these class ids are in _P_OBJCLS
        public async Task<int> CountClasses(List<string> classIds)
        {
            if (classIds.Count == 0)
            {
                return 0;
            }
            using SqlConnection connection = Connect();
            string sql = "SELECT COUNT(*) FROM _P_OBJCLS WHERE CLASS_ID IN @classIds";
            return await connection.ExecuteScalarAsync<int>(sql, new { classIds = classIds });
        }

        // Save the classes of one form: delete the old rows, insert the new ones (one transaction).
        // An empty list = no rows = the form can use all classes.
        // 2026-12-29 10:10 modified: classIds -> classes (+ FUN_ID, FUN_ID_BACK, '' is saved as NULL)
        public async Task Save(string formId, List<FormClassItem> classes)
        {
            using SqlConnection connection = Connect();
            await connection.OpenAsync();
            using SqlTransaction transaction = connection.BeginTransaction();

            await connection.ExecuteAsync(
                "DELETE FROM _P_FORMCLS WHERE FORM_ID = @formId",
                new { formId = formId }, transaction);

            // 2026-12-29 10:10 modified: + FUN_ID, FUN_ID_BACK
            string sqlInsert = """
            INSERT INTO _P_FORMCLS (FORM_ID, CLASS_ID, IS_STOP, REMARK, FUN_ID, FUN_ID_BACK)
            VALUES (@formId, @classId, 0, NULL, NULLIF(@funId, ''), NULLIF(@funIdBack, ''))
            """;
            foreach (FormClassItem item in classes)
            {
                await connection.ExecuteAsync(sqlInsert, new
                {
                    formId = formId,
                    classId = item.ClassId,
                    funId = item.FunId,
                    funIdBack = item.FunIdBack
                }, transaction);
            }

            transaction.Commit();
        }

        // ---------- used by the documents ----------

        // The 物件分類 dropdown of a form:
        //   classes that are not stopped, and (the form has no setting = all, or the class is set for the form).
        //   keepClassId = the class saved in an old document, always shown (so the old document still shows it).
        public async Task<List<ClassOption>> ClassOptions(string formId, string? keepClassId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT P.CLASS_ID AS ClassId, P.CLASS_NAME AS ClassName, ISNULL(P.IS_STOP, 0) AS IsStop
            FROM _P_OBJCLS AS P
            WHERE (ISNULL(P.IS_STOP, 0) = 0
                    AND (NOT EXISTS (SELECT 1 FROM _P_FORMCLS AS F
                                     WHERE F.FORM_ID = @formId AND ISNULL(F.IS_STOP, 0) = 0)
                         OR EXISTS (SELECT 1 FROM _P_FORMCLS AS F
                                    WHERE F.FORM_ID = @formId AND F.CLASS_ID = P.CLASS_ID
                                      AND ISNULL(F.IS_STOP, 0) = 0)))
               OR P.CLASS_ID = @keepClassId
            ORDER BY P.CLASS_ID
            """;
            IEnumerable<ClassOption> rows = await connection.QueryAsync<ClassOption>(sql,
                new { formId = formId, keepClassId = keepClassId ?? "" });
            return rows.ToList();
        }

        // Can the form use this class (the check when saving a document)
        public async Task<bool> ClassAllowed(string formId, string classId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT COUNT(*)
            FROM _P_OBJCLS AS P
            WHERE P.CLASS_ID = @classId
              AND ISNULL(P.IS_STOP, 0) = 0
              AND (NOT EXISTS (SELECT 1 FROM _P_FORMCLS AS F
                               WHERE F.FORM_ID = @formId AND ISNULL(F.IS_STOP, 0) = 0)
                   OR EXISTS (SELECT 1 FROM _P_FORMCLS AS F
                              WHERE F.FORM_ID = @formId AND F.CLASS_ID = P.CLASS_ID
                                AND ISNULL(F.IS_STOP, 0) = 0))
            """;
            int count = await connection.ExecuteScalarAsync<int>(sql,
                new { formId = formId, classId = classId });
            return count > 0;
        }
    }

    // One row of the setting page
    public class FormClassRow
    {
        public string FormId { get; set; } = "";
        public string? FormCaption { get; set; }
        public string? ParentId { get; set; }
        public string ClassText { get; set; } = "";              // 'G1,M1' ('' = all classes)
        public List<string> ClassIds { get; set; } = new List<string>();
        public List<FormClassItem> Classes { get; set; } = new List<FormClassItem>();   // 2026-12-29 10:10 added
    }

    // 2026-12-29 10:10 added: one row of _P_FORMCLS (form + class + 傳票類型)
    public class FormClassItem
    {
        public string? FormId { get; set; }
        public string? ClassId { get; set; }
        public string? FunId { get; set; }          // 傳票類型 出貨 / 進貨 ('' = not set)
        public string? FunIdBack { get; set; }      // 傳票類型 退貨 ('' = not set)
    }

    // 2026-12-29 10:10 added: one 傳票類型 of the dropdown (A_FUNCTION_IDEN)
    public class FunOption
    {
        public string FunId { get; set; } = "";
        public string? FunName { get; set; }
        public bool IsEnable { get; set; }
    }

    // POST body of /BSSFormClass/Save
    // 2026-12-29 10:10 modified: ClassIds -> Classes
    public class FormClassSaveModel
    {
        public string? FormId { get; set; }
        public List<FormClassItem>? Classes { get; set; }
    }
}
