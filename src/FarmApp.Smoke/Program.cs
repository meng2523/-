// 控制台冒烟测试：登录、菜单、25 张表加载，不属于发布程序。
using FarmApp.Core;

var cfg = new DbConfig { Host="127.0.0.1", Port=3307, Database="farm_enterprise", User="farm_app", Password="FarmApp_2026!" };
var db = new Db(cfg);
var auth = new AuthService(db);
var u = auth.Login("owner", "Owner_2026!");
Console.WriteLine(u == null ? "LOGIN FAIL" : $"LOGIN OK {u.Login} {u.RoleCode}");
var menu = auth.LoadMenu(u!.Id);
Console.WriteLine($"MENU {menu.Count} roots, first={menu.First().Name}, children={menu.First().Children.Count}");
var schema = new SchemaService(db);
foreach (var key in SchemaService.Defs.Keys)
{
    var t = schema.Get(key);
    var dt = schema.LoadData(t);
    Console.WriteLine($"{key,-14} {t.TableName,-22} rows={dt.Rows.Count,5} cols={t.Columns.Count} fk={t.ForeignKeys.Count()} pk={t.Pk.Name}");
}
var c = schema.Get("cultures");
var row = schema.LoadData(c).Rows[0];
Console.WriteLine("sample " + string.Join(" | ", row.ItemArray.Take(4)));


