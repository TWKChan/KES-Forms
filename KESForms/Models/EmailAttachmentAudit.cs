using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KESForms.Models
{
    public class EmailAttachmentAudit
    {
        public int Id { get; set; }
        public string Attachment { get; set; }
        public string ContentID { get; set; }
        public byte[] BuildFile { get; set; }
        public string FileName { get; set; }
        public EmailAudit Email { get; set; }
    }
}