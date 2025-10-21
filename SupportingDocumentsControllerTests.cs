using Microsoft.VisualStudio.TestTools.UnitTesting;
using Progpoep2.Controllers;
using Progpoep2.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using System.Linq;
using System;

using Microsoft.AspNetCore.Http;
using System.IO;
using System.Text;

namespace progunitTest
{
    [TestClass]
    public class SupportingDocumentsControllerTests
    {
        private CmcsSystemContext GetSqlServerContext()
        {
            var options = new DbContextOptionsBuilder<CmcsSystemContext>()
                .UseSqlServer("Data Source=Shuayb-Pc;Database=CMCS System;Integrated Security=True;Connect Timeout=30;Encrypt=True;Trust Server Certificate=True;Application Intent=ReadWrite;Multi Subnet Failover=False")
                .Options;

            return new CmcsSystemContext(options);
        }

        private SupportingDocument CreateTestDocument(int claimId = 1)
        {
            return new SupportingDocument
            {
                ClaimId = claimId,
                FileName = "TestFile.txt",
                FileType = "text/plain",
                FileSizeKb = 1,
                UploadDate = DateTime.Now,
                EncryptedFile = new byte[] { 0x01, 0x02 }
            };
        }

        [TestMethod]
        public async Task Create_Post_AddsNewDocument_WithSqlServer()
        {
            using var context = GetSqlServerContext();
            var controller = new SupportingDocumentsController(context);

            var fileContent = "Hello World from test";
            var stream = new MemoryStream(Encoding.UTF8.GetBytes(fileContent));
            IFormFile fakeFile = new FormFile(stream, 0, stream.Length, "EncryptedFile", "test.txt")
            {
                Headers = new HeaderDictionary(),
                ContentType = "text/plain"
            };
            stream.Position = 0;

            // Ensure Claim exists
            if (!context.Claims.Any(c => c.ClaimId == 2))
            {
                context.Claims.Add(new Claim { ClaimId = 2, HoursWorked = 5, HourlyRate = 10 });
                context.SaveChanges();
            }

            var newDoc = new SupportingDocument { ClaimId = 2 };

            try
            {
                var result = await controller.Create(newDoc, fakeFile) as RedirectToActionResult;
                Assert.IsNotNull(result);
                Assert.AreEqual(nameof(SupportingDocumentsController.Index), result.ActionName);

                var docInDb = context.SupportingDocuments.FirstOrDefault(d => d.FileName == "test.txt");
                Assert.IsNotNull(docInDb);
            }
            catch (Exception ex)
            {
                Assert.Fail("Exception thrown: " + ex.Message);
            }
        }

        [TestMethod]
        public async Task Edit_Post_UpdatesDocument_WithSqlServer()
        {
            using var context = GetSqlServerContext();
            var controller = new SupportingDocumentsController(context);

            // Ensure a Lecturer exists
            if (!context.Lecturers.Any(l => l.LecturerId == 1))
                context.Lecturers.Add(new Lecturer { LecturerId = 1, FullName = "Test Lecturer" });

            context.SaveChanges();

            // Add a Claim without specifying ClaimId
            var claim = new Claim
            {
                LecturerId = 1,      // Foreign key
                HoursWorked = 5,
                HourlyRate = 10,
                ClaimMonth = (DateTime.Now.Month).ToString()
            };
            context.Claims.Add(claim);
            context.SaveChanges(); // ClaimId now auto-generated

            // Add a SupportingDocument for the claim
            var doc = new SupportingDocument
            {
                ClaimId = claim.ClaimId,       // use generated ID
                FileName = "TestFile.pdf", // must satisfy CHECK constraint
                FileSizeKb = 1,
                UploadDate = DateTime.Now,
                EncryptedFile = new byte[] { 0x01, 0x02 }
            };
            context.SupportingDocuments.Add(doc);
            context.SaveChanges();

            // Update the file name
            doc.FileName = "UpdatedFile.pdf";

            try
            {
                var result = await controller.Edit(doc.DocumentId, doc) as RedirectToActionResult;

                Assert.IsNotNull(result);
                Assert.AreEqual(nameof(SupportingDocumentsController.Index), result.ActionName);

                var updated = context.SupportingDocuments.First(d => d.DocumentId == doc.DocumentId);
                Assert.AreEqual("UpdatedFile.pdf", updated.FileName);
            }
            catch (Exception ex)
            {
                Assert.Fail("Exception thrown: " + ex.Message);
            }
        }


        [TestMethod]
        public async Task DeleteConfirmed_RemovesDocument_WithSqlServer()
        {
            using var context = GetSqlServerContext();
            var controller = new SupportingDocumentsController(context);

            var claim = new Claim
            {
                LecturerId = 1,
                HoursWorked = 5,
                HourlyRate = 10,
                ClaimMonth = (DateTime.Now.Month).ToString() // or any valid integer representing the month
            };
            context.Claims.Add(claim);
            context.SaveChanges();


            // Then assign the auto-generated ClaimId to your document
            var doc = new SupportingDocument
            {
                ClaimId = claim.ClaimId,
                FileName = "TestDelete.txt",
                FileSizeKb = 1,
                UploadDate = DateTime.Now,
                EncryptedFile = new byte[] { 0x01, 0x02 }
            };
            context.SupportingDocuments.Add(doc);
            context.SaveChanges();


            try
            {
                var result = await controller.DeleteConfirmed(doc.DocumentId) as RedirectToActionResult;
                Assert.IsNotNull(result);
                Assert.AreEqual(nameof(SupportingDocumentsController.Index), result.ActionName);

                var docInDb = context.SupportingDocuments.FirstOrDefault(d => d.DocumentId == doc.DocumentId);
                Assert.IsNull(docInDb);
            }
            catch (Exception ex)
            {
                Assert.Fail("Exception thrown: " + ex.Message);
            }
        }

        [TestMethod]
        public async Task Details_ReturnsDocument_WithSqlServer()
        {
            using var context = GetSqlServerContext();
            var controller = new SupportingDocumentsController(context);

            // Ensure required Lecturer exists (FK constraint)
            if (!context.Lecturers.Any(l => l.LecturerId == 1))
            {
                context.Lecturers.Add(new Lecturer
                {
                    LecturerId = 1,
                    FullName = "Test Lecturer"
                });
                context.SaveChanges();
            }

            // Ensure required Claim exists (FK constraint to Lecturer)
            if (!context.Claims.Any(c => c.ClaimId == 2))
            {
                context.Claims.Add(new Claim
                {
                    ClaimId = 2,
                    LecturerId = 1,
                    HoursWorked = 5,
                    HourlyRate = 10,
                    ClaimMonth = (DateTime.Now.Month).ToString() // required non-null column
                });
                context.SaveChanges();
            }

            // Create a SupportingDocument with valid FileType
            var doc = new SupportingDocument
            {
                ClaimId = 2, // Must match existing claim
                FileName = "TestFile.txt", // Must satisfy CHECK constraint
                FileSizeKb = 1,
                UploadDate = DateTime.Now,
                EncryptedFile = new byte[] { 0x01, 0x02 }
            };

            context.SupportingDocuments.Add(doc);
            context.SaveChanges();

            try
            {
                var result = await controller.Details(doc.DocumentId) as ViewResult;
                Assert.IsNotNull(result, "ViewResult was null.");

                var model = result?.Model as SupportingDocument;
                Assert.IsNotNull(model, "Model was null.");
                Assert.AreEqual(doc.FileName, model.FileName);
            }
            catch (Exception ex)
            {
                Assert.Fail("Exception thrown: " + ex.Message);
            }
        }


        [TestMethod]
        public async Task Index_ReturnsAllDocuments_WithSqlServer()
        {
            using var context = GetSqlServerContext();
            var controller = new SupportingDocumentsController(context);

            // Ensure a Lecturer exists
            if (!context.Lecturers.Any(l => l.LecturerId == 1))
                context.Lecturers.Add(new Lecturer { LecturerId = 1, FullName = "Test Lecturer" });
            context.SaveChanges();

            // Add a Claim WITHOUT manually setting ClaimId
            var claim = new Claim
            {
                LecturerId = 1, // foreign key
                HoursWorked = 5,
                HourlyRate = 10,
                ClaimMonth = (DateTime.Now.Month).ToString()
            };
            context.Claims.Add(claim);
            context.SaveChanges(); // ClaimId now auto-generated

            // Add a SupportingDocument for this claim
            var doc = new SupportingDocument
            {
                ClaimId = claim.ClaimId,
                FileName = "TestFile.pdf", // must satisfy CHECK constraint
                FileSizeKb = 1,
                UploadDate = DateTime.Now,
                EncryptedFile = new byte[] { 0x01, 0x02 }
            };
            context.SupportingDocuments.Add(doc);
            context.SaveChanges();

            try
            {
                var result = await controller.Index() as ViewResult;
                Assert.IsNotNull(result);
                var model = result?.Model as System.Collections.Generic.List<SupportingDocument>;
                Assert.IsNotNull(model);
                Assert.IsTrue(model.Count >= 1);
            }
            catch (Exception ex)
            {
                Assert.Fail("Exception thrown: " + ex.Message);
            }
        }
    }

}
