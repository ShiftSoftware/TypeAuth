using Microsoft.VisualStudio.TestTools.UnitTesting;
using ShiftSoftware.TypeAuth.Core;
using System.Collections.Generic;
using System.Text.Json;
using ShiftSoftware.TypeAuth.Shared.ActionTrees;

namespace ShiftSoftware.TypeAuth.Tests.ERP
{
    [TestClass()]
    public class DynamicActions
    {
        public DynamicActions()
        {
            var data = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("_1", "One"),
                new KeyValuePair<string, string>("_2", "Two"),
                new KeyValuePair<string, string>("_3", "Three"),
                new KeyValuePair<string, string>("_4", "Four"),
                new KeyValuePair<string, string>("_5", "Five"),
                new KeyValuePair<string, string>("_6", "Six"),
            };

            DataLevel.Cities.Expand(data);
            DataLevel.Countries.Expand(data);
            DataLevel.Companies.Expand(data);
            DataLevel.Departments.Expand(data);
            DataLevel.DiscountByDepartment.Expand(data);
        }

        [TestMethod("Full Access On All Cities")]
        public void FullAccessOnAllCities()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Cities = new List<Access> { Access.Read, Access.Write, Access.Delete, Access.Maximum }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_1"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_2"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_3"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_4"));


            Assert.IsFalse(typeAuth.CanRead(DataLevel.Countries, "_1"));
            Assert.IsFalse(typeAuth.CanRead(DataLevel.Countries, "_2"));
            Assert.IsFalse(typeAuth.CanRead(DataLevel.Countries, "_3"));
            Assert.IsFalse(typeAuth.CanRead(DataLevel.Countries, "_4"));

            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Companies, "_1"));
            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Companies, "_2"));
            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Companies, "_3"));
            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Companies, "_4"));
            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Companies, "_5"));

            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_1"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_2"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_3"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_4"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_5"));
        }

        [TestMethod("Full Access On All Countries")]
        public void FullAccessOnAllCountries()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Countries = new List<Access> { Access.Read, Access.Write, Access.Delete, Access.Maximum }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Countries, "_1"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Countries, "_2"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Countries, "_3"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Countries, "_4"));
        }

        [TestMethod("Full Access On All Companies")]
        public void FullAccessOnAllCompanies()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Companies = new List<Access> { Access.Read, Access.Write, Access.Delete, Access.Maximum }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Companies, "_1"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Companies, "_2"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Companies, "_3"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Companies, "_4"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Companies, "_5"));

            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Companies, "_1"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Companies, "_2"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Companies, "_3"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Companies, "_4"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Companies, "_5"));
        }

        [TestMethod("Full Access On All Departments")]
        public void FullAccessOnAllDepartments()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new List<Access> { Access.Read, Access.Write, Access.Delete, Access.Maximum }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_3"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_4"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_5"));

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1", "_1"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1", "_2"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1", "_3"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1", "_4"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1", "_5"));

            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_3"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_4"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_5"));

            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1", "_1"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1", "_2"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1", "_3"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1", "_4"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1", "_5"));

            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_3"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_4"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_5"));

            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1", "_1"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1", "_2"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1", "_3"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1", "_4"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1", "_5"));
        }

        [TestMethod("Full Access On All Departments - WildCard")]
        public void FullAccessOnAllDepartments_WildCard()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new List<Access> { Access.Read, Access.Write, Access.Delete, Access.Maximum }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_3"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_4"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_5"));

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1", "_1"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1", "_2"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1", "_3"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1", "_4"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1", "_5"));

            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_3"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_4"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_5"));

            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1", "_1"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1", "_2"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1", "_3"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1", "_4"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1", "_5"));

            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_3"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_4"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_5"));

            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1", "_1"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1", "_2"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1", "_3"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1", "_4"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1", "_5"));
        }

        [TestMethod("Access On Certain Cities")]
        public void AccessOnCertainCities()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Cities = new
                        {
                            _2 = new List<Access> { Access.Maximum },
                            _3 = new List<Access> { Access.Maximum },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, "_1"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_2"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_3"));
            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, "_4"));
        }

        [TestMethod("Access On Self City")]
        public void AccessOnSelfCity()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Cities = new
                        {
                            _shift_software_type_auth_core_self_reference = new List<Access> { Access.Maximum },
                            _2 = new List<Access> { Access.Maximum },
                            _3 = new List<Access> { Access.Maximum },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, "_1", null));
            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, null, null));

            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, "_1"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_1", "_1")); //True
            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, "_1", "_2"));
            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, "_1", "_3"));
            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, "_1", "_4"));

            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_2"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_2", "_1"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_2", "_2"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_2", "_3"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_2", "_4"));

            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_3"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_3", "_1"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_3", "_2"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_3", "_3"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_3", "_4"));

            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, "_4"));
            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, "_4", "_1"));
            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, "_4", "_2"));
            Assert.IsFalse(typeAuth.CanAccess(DataLevel.Cities, "_4", "_3"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_4", "_4")); //True
        }

        [TestMethod("Certain Access On Departments")]
        public void CertainAccessOnDepartments()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new
                        {
                            _shift_software_type_auth_core_self_reference = new List<Access> { Access.Read, Access.Write },
                            _2 = new List<Access> { Access.Read, Access.Write, Access.Delete },
                            _3 = new List<Access> { Access.Read },
                            _4 = new List<Access> { Access.Read, Access.Write },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsFalse(typeAuth.CanRead(DataLevel.Departments, "_1"));
            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Departments, "_1"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_1"));

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1", "_1"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1", "_1"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_1", "_1"));

            Assert.IsFalse(typeAuth.CanRead(DataLevel.Departments, "_1", "_2"));
            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Departments, "_1", "_2"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_1", "_2"));

            Assert.IsFalse(typeAuth.CanRead(DataLevel.Departments, "_1", "_3"));
            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Departments, "_1", "_3"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_1", "_3"));

            Assert.IsFalse(typeAuth.CanRead(DataLevel.Departments, "_1", "_5"));
            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Departments, "_1", "_5"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_1", "_5"));


            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_2"));

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_2", "_1"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_2", "_2"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_2", "_3"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_2", "_4"));

            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_2", "_1"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_2", "_2"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_2", "_3"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_2", "_4"));

            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_2", "_1"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_2", "_2"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_2", "_3"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_2", "_4"));

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_3"));
            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Departments, "_3"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_3"));

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_3", "_1"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_3", "_2"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_3", "_3"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_3", "_4"));

            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Departments, "_3", "_1"));
            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Departments, "_3", "_2"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_3", "_3"));
            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Departments, "_3", "_4"));

            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_3", "_1"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_3", "_2"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_3", "_3"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_3", "_4"));

        }

        [TestMethod("Multiple Access Trees")]
        public void MultipleAccessTress()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new
                        {
                            _shift_software_type_auth_core_self_reference = new List<Access> { Access.Read },
                            _1 = new List<Access> { Access.Read }
                        }
                    }
                }))
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new
                        {
                            _shift_software_type_auth_core_self_reference = new List<Access> { Access.Read, Access.Write, Access.Delete },
                            _1 = new List<Access> { Access.Write }
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1"));

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_2", "_2"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_2", "_2"));
        }

        [TestMethod("Text Action")]
        public void TextAction()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        DiscountByDepartment = new
                        {
                            _shift_software_type_auth_core_self_reference = "80",
                            _2 = "20",
                            _3 = "30",
                            _4 = "40",
                        }
                    }
                }))
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        DiscountByDepartment = new
                        {
                            _shift_software_type_auth_core_self_reference = "85",
                            _4 = "60"
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.AreEqual("20", typeAuth.AccessValue(DataLevel.DiscountByDepartment, "_2"));
            Assert.AreEqual("30", typeAuth.AccessValue(DataLevel.DiscountByDepartment, "_3"));
            Assert.AreEqual("60", typeAuth.AccessValue(DataLevel.DiscountByDepartment, "_4"));

            Assert.AreEqual("85", typeAuth.AccessValue(DataLevel.DiscountByDepartment, "_1", "_1"));
            Assert.AreEqual("85", typeAuth.AccessValue(DataLevel.DiscountByDepartment, "_2", "_2"));
            Assert.AreEqual("85", typeAuth.AccessValue(DataLevel.DiscountByDepartment, "_3", "_3"));
            Assert.AreEqual("85", typeAuth.AccessValue(DataLevel.DiscountByDepartment, "_4", "_4"));
        }

        [TestMethod("Null ID reads the value of the unassigned row")]
        [DataRow("""{"DataLevel":{"DiscountByDepartmentDecimal":{"_1":10,"_shift_software_type_auth_core_empty_or_null":5}}}""", 5)]
        [DataRow("""{"DataLevel":{"DiscountByDepartmentDecimal":{"_1":10}}}""", 0)]
        [DataRow("""{"DataLevel":{"DiscountByDepartmentDecimal":3}}""", 0)]
        [DataRow("""{"DataLevel":{"DiscountByDepartmentDecimal":["m"]}}""", 100)]
        public void NullIdReadsTheValueOfTheUnassignedRow(string accessTree, int expected)
        {
            var typeAuth = new TypeAuthContextBuilder().AddAccessTree(accessTree).AddActionTree<DataLevel>().Build();
            var action = DataLevel.DiscountByDepartmentDecimal;

            Assert.AreEqual(expected, typeAuth.AccessValue(action, null));
            Assert.AreEqual(expected, typeAuth.AccessValue(action, TypeAuthContext.EmptyOrNullKey));
            Assert.AreEqual(expected >= 5, typeAuth.Covers(action, "5", null));
        }

        [TestMethod("Decimal Action")]
        public void DecimalAction()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        DiscountByDepartmentDecimal = new
                        {
                            _shift_software_type_auth_core_self_reference = 80,
                            _2 = 20,
                            _3 = 30,
                            _4 = 40,
                        }
                    }
                }))
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        DiscountByDepartmentDecimal = new
                        {
                            _shift_software_type_auth_core_self_reference = 85,
                            _4 = 60
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            System.Diagnostics.Debug.WriteLine(typeAuth.GenerateMergedAccessTree());

            Assert.AreEqual(20, typeAuth.AccessValue(DataLevel.DiscountByDepartmentDecimal, "_2"));
            Assert.AreEqual(30, typeAuth.AccessValue(DataLevel.DiscountByDepartmentDecimal, "_3"));
            Assert.AreEqual(60, typeAuth.AccessValue(DataLevel.DiscountByDepartmentDecimal, "_4"));

            Assert.AreEqual(85, typeAuth.AccessValue(DataLevel.DiscountByDepartmentDecimal, "_1", "_1"));
            Assert.AreEqual(85, typeAuth.AccessValue(DataLevel.DiscountByDepartmentDecimal, "_2", "_2"));
            Assert.AreEqual(85, typeAuth.AccessValue(DataLevel.DiscountByDepartmentDecimal, "_3", "_3"));
            Assert.AreEqual(85, typeAuth.AccessValue(DataLevel.DiscountByDepartmentDecimal, "_4", "_4"));
        }

        [TestMethod("Wild Card And Normal Access Tree")]
        public void WildCardAndNormalAccessTree()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new List<Access> { Access.Read }
                }))
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new List<Access> { Access.Read, Access.Write }
                    }
                }))
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new
                        {
                            _shift_software_type_auth_core_self_reference = new List<Access> { Access.Read, Access.Write, Access.Delete },
                            _1 = new List<Access> { Access.Read, Access.Write, Access.Delete }
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Companies, "_2"));

            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_2"));

            Assert.IsFalse(typeAuth.CanWrite(DataLevel.Companies, "_2"));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, "_2"));

            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_2", "_2"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_2", "_2"));

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1"));
        }

        [TestMethod("Multiple Action Trees")]
        public void MultipleActionTrees()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Cities = new List<Access> { Access.Read, Access.Write, Access.Delete, Access.Maximum }
                    }
                }))
                .AddActionTree<CRMActions>()
                .AddActionTree<DataLevel>()
                .AddActionTree<SystemActions>()
                .Build();

            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_1"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_2"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_3"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_4"));
        }

        [TestMethod("Multiple TypeAuth Context")]
        public void MultipleContext()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Cities = new List<Access> { Access.Maximum },
                        Departments = new
                        {
                            _1 = new List<Access> { Access.Read, Access.Write, Access.Delete },
                            _2 = new List<Access> { Access.Read, Access.Write, Access.Delete },
                            _3 = new List<Access> { Access.Read, Access.Write, Access.Delete },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            var typeAuth2 = new TypeAuthContextBuilder()
               .AddAccessTree(JsonSerializer.Serialize(new
               {
                   DataLevel = new
                   {
                       Cities = new
                       {
                           _1 = new List<Access> { Access.Maximum },
                           _10 = new List<Access> { Access.Maximum },
                           _20 = new List<Access> { Access.Maximum },
                       },
                       Departments = new
                       {
                           _1 = new List<Access> { Access.Read, Access.Write },
                       }
                   }
               }))
               .AddActionTree<DataLevel>()
               .Build();

            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_1"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_10"));
            Assert.IsTrue(typeAuth.CanAccess(DataLevel.Cities, "_20"));

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, "_3"));

            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, "_3"));

            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_2"));
            Assert.IsTrue(typeAuth.CanDelete(DataLevel.Departments, "_3"));


            Assert.IsTrue(typeAuth2.CanRead(DataLevel.Departments, "_1"));
            Assert.IsTrue(typeAuth2.CanWrite(DataLevel.Departments, "_1"));
            Assert.IsFalse(typeAuth2.CanDelete(DataLevel.Departments, "_1"));

            Assert.IsFalse(typeAuth2.CanRead(DataLevel.Departments, "_2"));
            Assert.IsFalse(typeAuth2.CanWrite(DataLevel.Departments, "_2"));
            Assert.IsFalse(typeAuth2.CanDelete(DataLevel.Departments, "_2"));

            Assert.IsFalse(typeAuth2.CanRead(DataLevel.Departments, "_3"));
            Assert.IsFalse(typeAuth2.CanWrite(DataLevel.Departments, "_3"));
            Assert.IsFalse(typeAuth2.CanDelete(DataLevel.Departments, "_3"));
        }

        [TestMethod("Get Accessible Items - Wildcard")]
        public void GetAccessibleItems_Wildcard()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Cities = new List<Access> { Access.Read, Access.Write, Access.Delete, Access.Maximum }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsTrue(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read).WildCard);
            Assert.IsTrue(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Write).WildCard);
            Assert.IsTrue(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Delete).WildCard);
            Assert.IsTrue(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Maximum).WildCard);

            Assert.IsTrue(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read || x == Access.Write).WildCard);
        }

        [TestMethod("Get Accessible Items - Ids")]
        public void GetAccessibleItems_Ids()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Cities = new
                        {
                            _shift_software_type_auth_core_self_reference = new List<Access> { Access.Read, Access.Write },
                            _1 = new List<Access> { },
                            _2 = new List<Access> { Access.Read },
                            _3 = new List<Access> { Access.Write },
                            _4 = new List<Access> { Access.Delete },
                            _5 = new List<Access> { Access.Read, Access.Write },
                            _6 = new List<Access> { Access.Read, Access.Write, Access.Delete, Access.Maximum },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read).WildCard);
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Write).WildCard);
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Delete).WildCard);
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Maximum).WildCard);
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read || x == Access.Write).WildCard);

            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read).AccessibleIds.Contains("_1"));
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Write).AccessibleIds.Contains("_1"));
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Delete).AccessibleIds.Contains("_1"));
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Maximum).AccessibleIds.Contains("_1"));

            Assert.IsTrue(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read).AccessibleIds.Contains("_2"));
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Write).AccessibleIds.Contains("_2"));
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Delete).AccessibleIds.Contains("_2"));
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Maximum).AccessibleIds.Contains("_2"));

            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read).AccessibleIds.Contains("_3"));
            Assert.IsTrue(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Write).AccessibleIds.Contains("_3"));
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Delete).AccessibleIds.Contains("_3"));
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Maximum).AccessibleIds.Contains("_3"));

            Assert.IsTrue(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read).AccessibleIds.Contains("_5"));
            Assert.IsTrue(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Write).AccessibleIds.Contains("_5"));
            Assert.IsTrue(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read || x == Access.Write).AccessibleIds.Contains("_5"));
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Delete).AccessibleIds.Contains("_5"));
            Assert.IsFalse(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Maximum).AccessibleIds.Contains("_5"));

            CollectionAssert.AreEqual(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read, "self").AccessibleIds, new List<string> { "self", "_2", "_5", "_6" });
            CollectionAssert.AreEqual(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Write, "I").AccessibleIds, new List<string> { "I", "_3", "_5", "_6" });
            CollectionAssert.AreEqual(typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Delete, "me").AccessibleIds, new List<string> { "_4", "_6" });
        }

        [TestMethod("Null ID treated as EmptyOrNullKey")]
        public void NullIdTreatedAsEmptyOrNullKey()
        {
            DataLevel.Departments.Expand(new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("_1", "One"),
                new KeyValuePair<string, string>("_2", "Two"),
            }, addEmptyOrNull: true);

            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new
                        {
                            _shift_software_type_auth_core_empty_or_null = new List<Access> { Access.Read, Access.Write },
                            _1 = new List<Access> { Access.Read },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.AreEqual(
                typeAuth.CanRead(DataLevel.Departments, TypeAuthContext.EmptyOrNullKey),
                typeAuth.CanRead(DataLevel.Departments, (string?)null));

            Assert.AreEqual(
                typeAuth.CanWrite(DataLevel.Departments, TypeAuthContext.EmptyOrNullKey),
                typeAuth.CanWrite(DataLevel.Departments, (string?)null));

            Assert.AreEqual(
                typeAuth.CanDelete(DataLevel.Departments, TypeAuthContext.EmptyOrNullKey),
                typeAuth.CanDelete(DataLevel.Departments, (string?)null));

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, (string?)null));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, (string?)null));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, (string?)null));

            Assert.IsTrue(typeAuth.Can(DataLevel.Departments, Access.Read, (string?)null));
            Assert.IsTrue(typeAuth.Can(DataLevel.Departments, Access.Write, (string?)null));
            Assert.IsFalse(typeAuth.Can(DataLevel.Departments, Access.Delete, (string?)null));

            Assert.IsTrue(typeAuth.CanRead(DataLevel.Departments, TypeAuthContext.EmptyOrNullKey));
            Assert.IsTrue(typeAuth.CanWrite(DataLevel.Departments, TypeAuthContext.EmptyOrNullKey));
            Assert.IsFalse(typeAuth.CanDelete(DataLevel.Departments, TypeAuthContext.EmptyOrNullKey));

            Assert.IsTrue(typeAuth.Can(DataLevel.Departments, Access.Read, TypeAuthContext.EmptyOrNullKey));
            Assert.IsTrue(typeAuth.Can(DataLevel.Departments, Access.Write, TypeAuthContext.EmptyOrNullKey));
            Assert.IsFalse(typeAuth.Can(DataLevel.Departments, Access.Delete, TypeAuthContext.EmptyOrNullKey));
        }

        [TestMethod("AccessibleItemsResult - HasAccessTo")]
        public void AccessibleItemsResult_HasAccessTo()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Cities = new
                        {
                            _1 = new List<Access> { Access.Read },
                            _2 = new List<Access> { Access.Read },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            var result = typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read);

            Assert.IsFalse(result.WildCard);
            Assert.IsTrue(result.HasAccessTo("_1"));
            Assert.IsTrue(result.HasAccessTo("_2"));
            Assert.IsFalse(result.HasAccessTo("_3"));
        }

        [TestMethod("AccessibleItemsResult - HasAccessTo with wildcard")]
        public void AccessibleItemsResult_HasAccessToWildcard()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Cities = new List<Access> { Access.Read }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            var result = typeAuth.GetAccessibleItems(DataLevel.Cities, x => x == Access.Read);

            Assert.IsTrue(result.WildCard);
            Assert.IsTrue(result.HasAccessTo("_1"));
            Assert.IsTrue(result.HasAccessTo("anything"));
        }

        [TestMethod("AccessibleItemsResult - ConvertIds")]
        public void AccessibleItemsResult_ConvertIds()
        {
            DataLevel.Departments.Expand(new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("_1", "One"),
                new KeyValuePair<string, string>("_2", "Two"),
                new KeyValuePair<string, string>("_3", "Three"),
            }, addEmptyOrNull: true);

            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new
                        {
                            _shift_software_type_auth_core_empty_or_null = new List<Access> { Access.Read },
                            _1 = new List<Access> { Access.Read },
                            _2 = new List<Access> { Access.Read },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            var result = typeAuth.GetAccessibleItems(DataLevel.Departments, x => x == Access.Read);
            var converted = result.ConvertIds<long>(x => long.Parse(x.TrimStart('_')));

            Assert.IsNotNull(converted);
            Assert.AreEqual(3, converted!.Count);
            Assert.IsNull(converted[0]);
            Assert.AreEqual(1L, converted[1]);
            Assert.AreEqual(2L, converted[2]);
        }

        [TestMethod("AccessibleItemsResult - ConvertIds returns null for wildcard")]
        public void AccessibleItemsResult_ConvertIdsWildcard()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new List<Access> { Access.Read }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            var result = typeAuth.GetAccessibleItems(DataLevel.Departments, x => x == Access.Read);
            var converted = result.ConvertIds<long>(x => long.Parse(x));

            Assert.IsNull(converted);
        }

        [TestMethod("GetReadableItems / GetWritableItems / GetDeletableItems")]
        public void GetReadableWritableDeletableItems()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new
                        {
                            _1 = new List<Access> { Access.Read },
                            _2 = new List<Access> { Access.Read, Access.Write },
                            _3 = new List<Access> { Access.Read, Access.Write, Access.Delete },
                            _4 = new List<Access> { Access.Delete },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            var readable = typeAuth.GetReadableItems(DataLevel.Departments);
            var writable = typeAuth.GetWritableItems(DataLevel.Departments);
            var deletable = typeAuth.GetDeletableItems(DataLevel.Departments);

            CollectionAssert.AreEquivalent(new[] { "_1", "_2", "_3" }, readable.AccessibleIds);
            CollectionAssert.AreEquivalent(new[] { "_2", "_3" }, writable.AccessibleIds);
            CollectionAssert.AreEquivalent(new[] { "_3", "_4" }, deletable.AccessibleIds);

            Assert.IsFalse(readable.WildCard);
            Assert.IsFalse(writable.WildCard);
            Assert.IsFalse(deletable.WildCard);
        }

        [TestMethod("GetReadableItems with self-reference")]
        public void GetReadableItems_SelfReference()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new
                        {
                            _shift_software_type_auth_core_self_reference = new List<Access> { Access.Read },
                            _1 = new List<Access> { Access.Read },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            var readable = typeAuth.GetReadableItems(DataLevel.Departments, "me");

            CollectionAssert.AreEqual(new[] { "me", "_1" }, readable.AccessibleIds);
        }

        [TestMethod("GetReadableItems / GetWritableItems / GetDeletableItems wildcard")]
        public void GetReadableWritableDeletableItems_Wildcard()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new List<Access> { Access.Read, Access.Write, Access.Delete }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            Assert.IsTrue(typeAuth.GetReadableItems(DataLevel.Departments).WildCard);
            Assert.IsTrue(typeAuth.GetWritableItems(DataLevel.Departments).WildCard);
            Assert.IsTrue(typeAuth.GetDeletableItems(DataLevel.Departments).WildCard);
        }

        [TestMethod("GetAccessibleItemsByAccess matches 4 individual calls")]
        public void GetAccessibleItemsByAccess_MatchesIndividualCalls()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new
                        {
                            _1 = new List<Access> { Access.Read },
                            _2 = new List<Access> { Access.Read, Access.Write },
                            _3 = new List<Access> { Access.Read, Access.Write, Access.Delete, Access.Maximum },
                            _4 = new List<Access> { Access.Delete },
                            _5 = new List<Access> { Access.Maximum },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            var byAccess = typeAuth.GetAccessibleItemsByAccess(DataLevel.Departments);

            var readSingle = typeAuth.GetAccessibleItems(DataLevel.Departments, x => x == Access.Read);
            var writeSingle = typeAuth.GetAccessibleItems(DataLevel.Departments, x => x == Access.Write);
            var deleteSingle = typeAuth.GetAccessibleItems(DataLevel.Departments, x => x == Access.Delete);
            var maximumSingle = typeAuth.GetAccessibleItems(DataLevel.Departments, x => x == Access.Maximum);

            Assert.AreEqual(readSingle.WildCard, byAccess.Read.WildCard);
            Assert.AreEqual(writeSingle.WildCard, byAccess.Write.WildCard);
            Assert.AreEqual(deleteSingle.WildCard, byAccess.Delete.WildCard);
            Assert.AreEqual(maximumSingle.WildCard, byAccess.Maximum.WildCard);

            CollectionAssert.AreEqual(readSingle.AccessibleIds, byAccess.Read.AccessibleIds);
            CollectionAssert.AreEqual(writeSingle.AccessibleIds, byAccess.Write.AccessibleIds);
            CollectionAssert.AreEqual(deleteSingle.AccessibleIds, byAccess.Delete.AccessibleIds);
            CollectionAssert.AreEqual(maximumSingle.AccessibleIds, byAccess.Maximum.AccessibleIds);
        }

        [TestMethod("GetAccessibleItemsByAccess with mixed wildcard and per-id grants")]
        public void GetAccessibleItemsByAccess_MixedWildcardAndIds()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        // Parent-level wildcard for Read only
                        Departments = new List<Access> { Access.Read }
                    }
                }))
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new
                        {
                            _1 = new List<Access> { Access.Write },
                            _2 = new List<Access> { Access.Delete },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            var byAccess = typeAuth.GetAccessibleItemsByAccess(DataLevel.Departments);

            Assert.IsTrue(byAccess.Read.WildCard);
            Assert.IsFalse(byAccess.Write.WildCard);
            Assert.IsFalse(byAccess.Delete.WildCard);
            Assert.IsFalse(byAccess.Maximum.WildCard);

            Assert.AreEqual(0, byAccess.Read.AccessibleIds.Count);
            CollectionAssert.AreEqual(new[] { "_1" }, byAccess.Write.AccessibleIds);
            CollectionAssert.AreEqual(new[] { "_2" }, byAccess.Delete.AccessibleIds);
        }

        [TestMethod("GetAccessibleItemsByAccess resolves self-reference for all levels")]
        public void GetAccessibleItemsByAccess_SelfReference()
        {
            var typeAuth = new TypeAuthContextBuilder()
                .AddAccessTree(JsonSerializer.Serialize(new
                {
                    DataLevel = new
                    {
                        Departments = new
                        {
                            _shift_software_type_auth_core_self_reference = new List<Access> { Access.Read, Access.Write, Access.Delete },
                            _1 = new List<Access> { Access.Read },
                        }
                    }
                }))
                .AddActionTree<DataLevel>()
                .Build();

            var byAccess = typeAuth.GetAccessibleItemsByAccess(DataLevel.Departments, "me");

            CollectionAssert.AreEqual(new[] { "me", "_1" }, byAccess.Read.AccessibleIds);
            CollectionAssert.AreEqual(new[] { "me" }, byAccess.Write.AccessibleIds);
            CollectionAssert.AreEqual(new[] { "me" }, byAccess.Delete.AccessibleIds);
        }
    }
}
