// 2026-12-04 15:10 added: left menu of the login user (moved from jsERP MenuController /api/menu)
// The menu is now sent to Vue as the shared prop "menu" (Filters/InertiaShareFilter.cs),
// so the layout does not need to call an API any more.
namespace coreERP.Services
{
    public class MenuService
    {
        private readonly ErpRepository _repository;

        public MenuService(ErpRepository repository)
        {
            _repository = repository;
        }

        // Top menus and their children
        public async Task<List<MenuItem>> BuildMenu(string userId, bool isSuper)
        {
            // 1. Read the menu rows of the login user (SP_MENU)
            List<MenuRow> rows = await _repository.Menu(userId, isSuper);

            // 2. Collect all FORM_ID, used to check if a parent exists
            List<string> formIds = new List<string>();
            foreach (MenuRow row in rows)
            {
                formIds.Add(row.FORM_ID ?? "");
            }

            // 3. Build top menus and their children
            List<MenuItem> menu = new List<MenuItem>();

            foreach (MenuRow root in rows)
            {
                // A row is a top menu when it has no parent, or its parent is not in the list
                bool hasParent = !string.IsNullOrWhiteSpace(root.PARENT_ID);
                if (hasParent && formIds.Contains(root.PARENT_ID!))
                {
                    continue;
                }

                MenuItem parent = ToMenuItem(root);

                foreach (MenuRow child in rows)
                {
                    if (child.PARENT_ID == root.FORM_ID)
                    {
                        parent.Children.Add(ToMenuItem(child));
                    }
                }

                menu.Add(parent);
            }

            return menu;
        }

        private MenuItem ToMenuItem(MenuRow row)
        {
            return new MenuItem
            {
                Id = row.ROW_ID,
                Code = row.FORM_ID ?? "",
                Name = row.FORM_CAPTION ?? "",
                SortNo = row.SORT_NO ?? "",
                Url = MenuUrl(row)
            };
        }

        // Make "/Controller/Action?route" ; no controller or action -> "#"
        private string MenuUrl(MenuRow row)
        {
            if (string.IsNullOrWhiteSpace(row.CONTROLLER_NAME) || string.IsNullOrWhiteSpace(row.ACTION_NAME))
            {
                return "#";
            }

            string path = "/" + Uri.EscapeDataString(row.CONTROLLER_NAME) + "/" + Uri.EscapeDataString(row.ACTION_NAME);

            if (!string.IsNullOrWhiteSpace(row.ROUTE_NAME))
            {
                path = path + "?" + row.ROUTE_NAME.TrimStart('?');
            }

            return path;
        }
    }

    // One menu item (sent to Vue as JSON: id, code, name, sortNo, url, children)
    public class MenuItem
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string SortNo { get; set; } = "";
        public string Url { get; set; } = "";
        public List<MenuItem> Children { get; set; } = new List<MenuItem>();
    }
}
