using Microsoft.Graph.Models;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.PTOSchema;
using UnifiedPlatform.WebApi.Modules.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.PTO.Services
{
    public class EmailService
    {
        private readonly IEmailService _emailService;
        private readonly IEmployeesService _employeeService;
        private readonly IRequestsService _requestsService;
        private readonly IFileService _fileService;
        private readonly IHostEnvironment environment;
        private readonly string adminAddress = "AtwellPTOAdmin@Atwell-Group.com";

        public EmailService(IEmailService emailService, IEmployeesService employeeService, IRequestsService requestsService, IFileService fileService, IHostEnvironment environment)
        {
            _emailService = emailService;
            _employeeService = employeeService;
            _requestsService = requestsService;
            _fileService = fileService;
            this.environment = environment;
        }

        public async Task SendNewRequestNotification(string username, string containerName, PtoRequest newRequest, PTOEmployee requestor, PTOEmployee supervisor)
        {
            var message = new Message();
            List<string> recipients = new();

            if (!environment.IsDevelopment())
            {
                recipients.Add(requestor.Email);
                recipients.Add(supervisor.Email);
                recipients.Add(adminAddress);
            }
            else { recipients.Add(requestor.Email); }

            IEnumerable<PTODelegate> delegates = await _employeeService.GetDelegatesAsync();
            delegates = delegates.Where(x => x.EmployeeNumber == requestor.EmployeeNumber);

            if (!environment.IsDevelopment())
            {
                foreach (PTODelegate dg in delegates)
                {
                    PTOEmployee? employee = await _employeeService.GetEmployeeByIdOrUsernameAsync(dg.SupervisorNumber);
                    if (employee != null)
                    {
                        recipients.Add(employee.Email);
                    }
                }
            }

            message.Body = new ItemBody
            {
                ContentType = BodyType.Html,
                Content = $"<b>Request Id:</b> {newRequest.Id}</br>" +
                          $"<b>Requested By:</b> {newRequest.FirstName} {newRequest.LastName}</br>" +
                          $"<b>Request Date:</b> {newRequest.RequestDate.ToLocalTime()} <br/>" +
                          $"<b>Employee Utilization Target:</b> {requestor.UtilizationTarget.ToString("P2")}</br>" +
                          $"<b>Employee Utilization Actual:</b> {requestor.UtilizationActual.ToString("P2")}</br>" +
                          $"<b>Employee Utilization Target v. Actual:</b> {requestor.UtilizationDelta.ToString("P2")}</br></br>" +

                          $"<b>PTO Start:</b> {newRequest.StartDate.ToLocalTime()}</br>" +
                          $"<b>PTO End:</b> {newRequest.EndDate.ToLocalTime()}</br>" +
                          $"<b>Total PTO Hours:</b> {newRequest.TotalHours}</br>" +
                          $"<b>Request Notes:</b> {newRequest.EmployeeNotes}</br></br>" +

                          "This is an automated message sent by the Atwell PTO system. If there are any issues, please report them to .support. <br/>" +
                          "PTO details can be viewed at https://portal.atwell.com/pto"
            };

            message.Subject = $"New PTO Request from {newRequest.FirstName} {newRequest.LastName}";

            IEnumerable<FileAttachmentViewModel> attachments = await _requestsService.GetAttachmentsByRequestIdAsync(newRequest.Id);
            var messageWithAttachments = await _fileService.AttachFilesToEmailAsync(containerName, message, attachments.ToList());
            await _emailService.SendEmailAsync(username, messageWithAttachments, recipients);
        }

        public async Task SendApprovedRequestNotification(string username, string containerName, PTORequestViewModel approvedRequest, PTOEmployee approver)
        {
            PTOEmployee? requestor = await _employeeService.GetEmployeeByIdOrUsernameAsync(approvedRequest.EmployeeNumber);
            if (requestor == null) { return; }

            var message = new Message();
            List<string> recipients = new();

            if (!environment.IsDevelopment())
            {
                recipients.Add(requestor.Email);
                recipients.Add(approver.Email);
                recipients.Add(adminAddress);
            }
            else { recipients.Add(requestor.Email); }

            IEnumerable<PTODelegate> delegates = await _employeeService.GetDelegatesAsync();
            delegates = delegates.Where(x => x.EmployeeNumber == requestor.EmployeeNumber);

            if (!environment.IsDevelopment())
            {
                foreach (PTODelegate dg in delegates)
                {
                    PTOEmployee? employee = await _employeeService.GetEmployeeByIdOrUsernameAsync(dg.SupervisorNumber);
                    if (employee == null) { continue; }
                    recipients.Add(employee.Email);
                }

                if (approver.EmployeeNumber != requestor.SupervisorNumber)
                {
                    PTOEmployee? supervisor = await _employeeService.GetEmployeeByIdOrUsernameAsync(requestor.SupervisorNumber);
                    if (supervisor != null)
                    {
                        recipients.Add(supervisor.Email);
                    }
                }
            }

            message.Body = new ItemBody
            {
                ContentType = BodyType.Html,
                Content = $"<b>Request Id:</b> {approvedRequest.Id}<br/>" +
                               $"<b>Requested By:</b> {approvedRequest.NameToString()}<br/>" +
                               $"<b>Request Date:</b> {approvedRequest.RequestDate.ToLocalTime()}<br/>" +
                               $"<b>Employee Utilization Target:</b> {requestor.UtilizationTarget.ToString("P2")}</br>" +
                               $"<b>Employee Utilization Actual:</b> {requestor.UtilizationActual.ToString("P2")}</br>" +
                               $"<b>Employee Utilization Target v. Actual:</b> {requestor.UtilizationDelta.ToString("P2")}</br></br>" +

                               $"<b>PTO Start:</b> {approvedRequest.StartDate.ToLocalTime()}</br>" +
                               $"<b>PTO End:</b> {approvedRequest.EndDate.ToLocalTime()}</br>" +
                               $"<b>Total PTO Hours:</b> {approvedRequest.TotalHours}</br>" +
                               $"<b>Request Notes:</b> {approvedRequest.EmployeeNotes}<br/><br/>" +

                               $"<b>Approval Date:</b> {approvedRequest.ApprovedDate?.ToLocalTime()}<br/>" +
                               $"<b>Approved By:</b> {approver.NameToString()}<br/>" +
                               $"<b>Approval Details:</b> {approvedRequest.ApprovedNotes}<br/><br/>" +

                               "This is an automated message sent by the Atwell PTO system.<br/>" +
                               "PTO details can be viewed at https://portal.atwell.com/pto"
            };

            message.Subject = $"PTO request for {requestor.NameToString()} approved";

            IEnumerable<FileAttachmentViewModel> attachments = await _requestsService.GetAttachmentsByRequestIdAsync(approvedRequest.Id);
            var messageWithAttachments = await _fileService.AttachFilesToEmailAsync(containerName, message, attachments.ToList());
            await _emailService.SendEmailAsync(username, messageWithAttachments, recipients);
        }

        public async Task SendDeniedRequestNotification(string containerName, string username, PTORequestViewModel deniedRequest, PTOEmployee denier)
        {
            PTOEmployee? requestor = await _employeeService.GetEmployeeByIdOrUsernameAsync(deniedRequest.EmployeeNumber);
            if (requestor == null) { return; }

            var message = new Message();
            List<string> recipients = new();

            if (!environment.IsDevelopment())
            {
                recipients.Add(requestor.Email);
                recipients.Add(denier.Email);
                recipients.Add(adminAddress);
            }
            else
            { recipients.Add(requestor.Email); }

            IEnumerable<PTODelegate> delegates = await _employeeService.GetDelegatesAsync();
            delegates = delegates.Where(x => x.EmployeeNumber == requestor.EmployeeNumber);

            if (!environment.IsDevelopment())
            {
                foreach (PTODelegate dg in delegates)
                {
                    PTOEmployee? employee = await _employeeService.GetEmployeeByIdOrUsernameAsync(dg.SupervisorNumber);
                    if (employee == null) { continue; }
                    recipients.Add(employee.Email);
                }

                if (denier.EmployeeNumber != requestor.SupervisorNumber)
                {
                    PTOEmployee? supervisor = await _employeeService.GetEmployeeByIdOrUsernameAsync(requestor.SupervisorNumber);
                    if (supervisor != null)
                    {
                        recipients.Add(supervisor.Email);
                    }
                }
            }

            message.Body = new ItemBody
            {
                ContentType = BodyType.Html,
                Content = $"<b>Request Id:</b> {deniedRequest.Id}</br>" +
                               $"<b>Requested By:</b> {deniedRequest.NameToString()}<br/>" +
                               $"<b>Request Date:</b> {deniedRequest.RequestDate.ToLocalTime()}<br/>" +
                               $"<b>Employee Utilization Target:</b> {requestor.UtilizationTarget.ToString("P2")}</br>" +
                               $"<b>Employee Utilization Actual:</b> {requestor.UtilizationActual.ToString("P2")}</br>" +
                               $"<b>Employee Utilization Target v. Actual:</b> {requestor.UtilizationDelta.ToString("P2")}</br></br>" +

                               $"<b>PTO Start:</b> {deniedRequest.StartDate.ToLocalTime()}</br>" +
                               $"<b>PTO End:</b> {deniedRequest.EndDate.ToLocalTime()}</br>" +
                               $"<b>Total PTO Hours:</b> {deniedRequest.TotalHours}</br>" +
                               $"<b>Request Notes:</b> {deniedRequest.EmployeeNotes}</br></br>" +

                               $"<b>Denial Date:</b> {deniedRequest.DeletedDate?.ToLocalTime()}<br/>" +
                               $"<b>Denied By:</b> {denier.NameToString()}<br/>" +
                               $"<b>Denial Notes:</b> {deniedRequest.DeletedNotes}<br/><br/>" +

                               "This is an automated message sent by the Atwell PTO system.<br/>" +
                               "PTO details can be viewed at https://portal.atwell.com/pto"
            };

            message.Subject = $"PTO request for {requestor.NameToString()} denied";

            IEnumerable<FileAttachmentViewModel> attachments = await _requestsService.GetAttachmentsByRequestIdAsync(deniedRequest.Id);
            var messageWithAttachments = await _fileService.AttachFilesToEmailAsync(containerName, message, attachments.ToList());
            await _emailService.SendEmailAsync(username, messageWithAttachments, recipients);
        }

        public async Task SendDeletedRequestNotification(string username, string containerName, PTORequestViewModel deletedRequest, PTOEmployee deleter)
        {
            PTOEmployee? requestor = await _employeeService.GetEmployeeByIdOrUsernameAsync(deletedRequest.EmployeeNumber);
            if (requestor == null) { return; }

            var message = new Message();
            List<string> recipients = new();

            if (!environment.IsDevelopment())
            {
                recipients.Add(requestor.Email);
                recipients.Add(adminAddress);

                if (deleter.EmployeeNumber != requestor.EmployeeNumber)
                {
                    recipients.Add(deleter.Email);
                }
            }
            else { recipients.Add(requestor.Email); }

            IEnumerable<PTODelegate> delegates = await _employeeService.GetDelegatesAsync();
            delegates = delegates.Where(x => x.EmployeeNumber == requestor.EmployeeNumber);

            if (!environment.IsDevelopment())
            {
                foreach (PTODelegate dg in delegates)
                {
                    PTOEmployee? employee = await _employeeService.GetEmployeeByIdOrUsernameAsync(dg.SupervisorNumber);
                    if (employee == null) { continue; }
                    recipients.Add(employee.Email);
                }

                if (deleter.EmployeeNumber != requestor.SupervisorNumber)
                {
                    PTOEmployee? supervisor = await _employeeService.GetEmployeeByIdOrUsernameAsync(requestor.SupervisorNumber);
                    if (supervisor != null)
                    {
                        recipients.Add(supervisor.Email);
                    }
                }
            }

            message.Body = new ItemBody
            {
                ContentType = BodyType.Html,
                Content = $"<b>Request Id:</b> {deletedRequest.Id}</br>" +
                               $"<b>Requested By:</b> {deletedRequest.NameToString()}<br/>" +
                               $"<b>Request Date:</b> {deletedRequest.RequestDate.ToLocalTime()}<br/>" +

                               $"<b>PTO Start:</b> {deletedRequest.StartDate.ToLocalTime()}</br>" +
                               $"<b>PTO End:</b> {deletedRequest.EndDate.ToLocalTime()}</br>" +
                               $"<b>Total PTO Hours:</b> {deletedRequest.TotalHours}</br>" +
                               $"<b>Request Notes:</b> {deletedRequest.EmployeeNotes}</br></br>" +

                               $"<b>Deleted Date:</b> {deletedRequest.DeletedDate?.ToLocalTime()}<br/>" +
                               $"<b>Deleted By:</b> {deleter.NameToString()}<br/><br/>" +

                               "This is an automated message sent by the Atwell PTO system.<br/>" +
                               "PTO details can be viewed at https://portal.atwell.com/pto"
            };

            message.Subject = $"PTO request for {requestor.NameToString()} deleted";

            IEnumerable<FileAttachmentViewModel> attachments = await _requestsService.GetAttachmentsByRequestIdAsync(deletedRequest.Id);
            var messageWithAttachments = await _fileService.AttachFilesToEmailAsync(containerName, message, attachments.ToList());
            await _emailService.SendEmailAsync(username, messageWithAttachments, recipients);
        }
    }
}
