using System.Net;
using Microsoft.Graph.Models;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.PTOSchema;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.PTO.Services
{
    public class EmailService
    {
        private readonly IEmailService _emailService;
        private readonly IEmployeesService _employeeService;
        private readonly IRequestsService _requestsService;
        private readonly IFileService _fileService;
        private readonly IGraphServiceClientWrapper _graphServiceClientWrapper;
        private readonly ILoggingService _loggingService;
        private readonly IHostEnvironment _environment;
        private readonly string adminAddress;

        public EmailService(
            IEmailService emailService,
            IEmployeesService employeeService,
            IRequestsService requestsService,
            IFileService fileService,
            IGraphServiceClientWrapper graphServiceClientWrapper,
            ILoggingService loggingService,
            IHostEnvironment environment,
            IConfiguration configuration)
        {
            _emailService = emailService;
            _employeeService = employeeService;
            _requestsService = requestsService;
            _fileService = fileService;
            _graphServiceClientWrapper = graphServiceClientWrapper;
            _loggingService = loggingService;
            _environment = environment;
            adminAddress = configuration["EmailConfig:AdminEmail"]!;
        }

        public async Task SendNewRequestNotification(string username, string containerName, PtoRequest newRequest, PTOEmployee requestor, PTOEmployee supervisor)
        {
            var message = new Message();
            List<string> recipients = new();

            if (!_environment.IsDevelopment())
            {
                recipients.Add(requestor.Email);
                recipients.Add(supervisor.Email);
            }
            else { recipients.Add(requestor.Email); }

            var delegatesResult = await _employeeService.GetDelegatesAsync();
            var delegates = delegatesResult?.IsSuccess == true
                ? delegatesResult.Value.Where(x => x.EmployeeNumber == requestor.EmployeeNumber)
                : [];

            if (!_environment.IsDevelopment())
            {
                foreach (PTODelegate dg in delegates)
                {
                    var employeeResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(dg.SupervisorNumber);
                    if (employeeResult.IsSuccess)
                    {
                        recipients.Add(employeeResult.Value.Email);
                    }
                }
            }

            var timeZoneId = await _graphServiceClientWrapper.ResolveCurrentUserTimeZoneIdByUsernameAsync(username);

            message.Body = new ItemBody
            {
                ContentType = BodyType.Html,
                Content = $$"""
                          <b>Request Id:</b> {{newRequest.Id}}<br />
                          <b>Requested By:</b> {{WebUtility.HtmlEncode($"{newRequest.FirstName} {newRequest.LastName}")}}<br />
                          <b>Request Date:</b> {{newRequest.RequestDate.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>Employee Utilization Target:</b> {{requestor.UtilizationTarget.ToString("P2")}}<br />
                          <b>Employee Utilization Actual:</b> {{requestor.UtilizationActual.ToString("P2")}}<br />
                          <b>Employee Utilization Target v. Actual:</b> {{requestor.UtilizationDelta.ToString("P2")}}<br /><br />

                          <b>PTO Start:</b> {{newRequest.StartDate.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>PTO End:</b> {{newRequest.EndDate.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>Total PTO Hours:</b> {{newRequest.TotalHours}}<br />
                          <b>Request Notes:</b> {{WebUtility.HtmlEncode(newRequest.EmployeeNotes)}}<br /><br />

                          This is an automated message sent by the Atwell PTO system. If there are any issues, please report them to .support. <br />
                          PTO details can be viewed at https://portal.atwell.com/pto
                          """
            };

            message.Subject = $"New PTO Request from {newRequest.FirstName} {newRequest.LastName}";

            var attachmentsResult = await _requestsService.GetAttachmentsByRequestIdAsync(newRequest.Id);
            var attachments = attachmentsResult.IsSuccess ? attachmentsResult.Value.ToList() : [];
            var messageWithAttachments = await _fileService.AttachFilesToEmailAsync(containerName, message, attachments);
            try
            {
                await _emailService.SendEmailAsync(username, messageWithAttachments, recipients);
            }
            catch (Exception ex)
            {
                await _loggingService.Log(new ClientLogViewModel
                {
                    Level = "Error",
                    Message = "Failed to send PTO new request notification email.",
                    Data = ex.Message,
                    Username = username,
                    Source = nameof(EmailService)
                });
            }
        }

        public async Task SendApprovedRequestNotification(string username, string containerName, PTORequestViewModel approvedRequest, PTOEmployee approver)
        {
            var requestorResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(approvedRequest.EmployeeNumber);
            if (requestorResult.IsFailure) { return; }

            var requestor = requestorResult.Value;
            var message = new Message();
            List<string> recipients = new();

            if (!_environment.IsDevelopment())
            {
                recipients.Add(requestor.Email);
                recipients.Add(approver.Email);
            }
            else { recipients.Add(requestor.Email); }

            var delegatesResult = await _employeeService.GetDelegatesAsync();
            var delegates = delegatesResult?.IsSuccess == true
                ? delegatesResult.Value.Where(x => x.EmployeeNumber == requestor.EmployeeNumber)
                : [];

            if (!_environment.IsDevelopment())
            {
                foreach (PTODelegate dg in delegates)
                {
                    var employeeResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(dg.SupervisorNumber);
                    if (employeeResult.IsFailure) { continue; }
                    recipients.Add(employeeResult.Value.Email);
                }

                if (approver.EmployeeNumber != requestor.SupervisorNumber)
                {
                    var supervisorResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(requestor.SupervisorNumber);
                    if (supervisorResult.IsSuccess)
                    {
                        recipients.Add(supervisorResult.Value.Email);
                    }
                }
            }

            var timeZoneId = await _graphServiceClientWrapper.ResolveCurrentUserTimeZoneIdByUsernameAsync(username);
            var approvalDateText = approvedRequest.ApprovedDate.HasValue
                ? approvedRequest.ApprovedDate.Value.ToLocalDateTime(timeZoneId).ToString()
                : string.Empty;

            message.Body = new ItemBody
            {
                ContentType = BodyType.Html,
                Content = $$"""
                          <b>Request Id:</b> {{approvedRequest.Id}}<br />
                          <b>Requested By:</b> {{WebUtility.HtmlEncode(approvedRequest.NameToString())}}<br />
                          <b>Request Date:</b> {{approvedRequest.RequestDate.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>Employee Utilization Target:</b> {{requestor.UtilizationTarget.ToString("P2")}}<br />
                          <b>Employee Utilization Actual:</b> {{requestor.UtilizationActual.ToString("P2")}}<br />
                          <b>Employee Utilization Target v. Actual:</b> {{requestor.UtilizationDelta.ToString("P2")}}<br /><br />

                          <b>PTO Start:</b> {{approvedRequest.StartDate.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>PTO End:</b> {{approvedRequest.EndDate.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>Total PTO Hours:</b> {{approvedRequest.TotalHours}}<br />
                          <b>Request Notes:</b> {{WebUtility.HtmlEncode(approvedRequest.EmployeeNotes)}}<br /><br />

                          <b>Approval Date:</b> {{approvalDateText}}<br />
                          <b>Approved By:</b> {{WebUtility.HtmlEncode(approver.NameToString())}}<br />
                          <b>Approval Details:</b> {{WebUtility.HtmlEncode(approvedRequest.ApprovedNotes)}}<br /><br />

                          This is an automated message sent by the Atwell PTO system.<br />
                          PTO details can be viewed at https://portal.atwell.com/pto
                          """
            };

            message.Subject = $"PTO request for {requestor.NameToString()} was approved";

            var attachmentsResult = await _requestsService.GetAttachmentsByRequestIdAsync(approvedRequest.Id);
            var attachments = attachmentsResult.IsSuccess ? attachmentsResult.Value.ToList() : [];
            var messageWithAttachments = await _fileService.AttachFilesToEmailAsync(containerName, message, attachments);
            try
            {
                await _emailService.SendEmailAsync(username, messageWithAttachments, recipients);
            }
            catch (Exception ex)
            {
                await _loggingService.Log(new ClientLogViewModel
                {
                    Level = "Error",
                    Message = "Failed to send PTO approved request notification email.",
                    Data = ex.Message,
                    Username = username,
                    Source = nameof(EmailService)
                });
            }
        }

        public async Task SendDeniedRequestNotification(string username, string containerName, PTORequestViewModel deniedRequest, PTOEmployee denier)
        {
            var requestorResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(deniedRequest.EmployeeNumber);
            if (requestorResult.IsFailure) { return; }

            var requestor = requestorResult.Value;
            var message = new Message();
            List<string> recipients = new();

            if (!_environment.IsDevelopment())
            {
                recipients.Add(requestor.Email);
                recipients.Add(denier.Email);
            }
            else
            { recipients.Add(requestor.Email); }

            var delegatesResult = await _employeeService.GetDelegatesAsync();
            var delegates = delegatesResult?.IsSuccess == true
                ? delegatesResult.Value.Where(x => x.EmployeeNumber == requestor.EmployeeNumber)
                : [];

            if (!_environment.IsDevelopment())
            {
                foreach (PTODelegate dg in delegates)
                {
                    var employeeResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(dg.SupervisorNumber);
                    if (employeeResult.IsFailure) { continue; }
                    recipients.Add(employeeResult.Value.Email);
                }

                if (denier.EmployeeNumber != requestor.SupervisorNumber)
                {
                    var supervisorResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(requestor.SupervisorNumber);
                    if (supervisorResult.IsSuccess)
                    {
                        recipients.Add(supervisorResult.Value.Email);
                    }
                }
            }

            var timeZoneId = await _graphServiceClientWrapper.ResolveCurrentUserTimeZoneIdByUsernameAsync(username);
            var denialDateText = deniedRequest.DeletedDate.HasValue
                ? deniedRequest.DeletedDate.Value.ToLocalDateTime(timeZoneId).ToString()
                : string.Empty;

            message.Body = new ItemBody
            {
                ContentType = BodyType.Html,
                Content = $$"""
                          <b>Request Id:</b> {{deniedRequest.Id}}<br />
                          <b>Requested By:</b> {{WebUtility.HtmlEncode(deniedRequest.NameToString())}}<br />
                          <b>Request Date:</b> {{deniedRequest.RequestDate.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>Employee Utilization Target:</b> {{requestor.UtilizationTarget.ToString("P2")}}<br />
                          <b>Employee Utilization Actual:</b> {{requestor.UtilizationActual.ToString("P2")}}<br />
                          <b>Employee Utilization Target v. Actual:</b> {{requestor.UtilizationDelta.ToString("P2")}}<br /><br />

                          <b>PTO Start:</b> {{deniedRequest.StartDate.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>PTO End:</b> {{deniedRequest.EndDate.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>Total PTO Hours:</b> {{deniedRequest.TotalHours}}<br />
                          <b>Request Notes:</b> {{WebUtility.HtmlEncode(deniedRequest.EmployeeNotes)}}<br /><br />

                          <b>Denial Date:</b> {{denialDateText}}<br />
                          <b>Denied By:</b> {{WebUtility.HtmlEncode(denier.NameToString())}}<br />
                          <b>Denial Notes:</b> {{WebUtility.HtmlEncode(deniedRequest.DeletedNotes)}}<br /><br />

                          This is an automated message sent by the Atwell PTO system.<br />
                          PTO details can be viewed at https://portal.atwell.com/pto
                          """
            };

            message.Subject = $"PTO request for {requestor.NameToString()} was denied";

            var attachmentsResult = await _requestsService.GetAttachmentsByRequestIdAsync(deniedRequest.Id);
            var attachments = attachmentsResult.IsSuccess ? attachmentsResult.Value.ToList() : [];
            var messageWithAttachments = await _fileService.AttachFilesToEmailAsync(containerName, message, attachments);
            try
            {
                await _emailService.SendEmailAsync(username, messageWithAttachments, recipients);
            }
            catch (Exception ex)
            {
                await _loggingService.Log(new ClientLogViewModel
                {
                    Level = "Error",
                    Message = "Failed to send PTO denied request notification email.",
                    Data = ex.Message,
                    Username = username,
                    Source = nameof(EmailService)
                });
            }
        }

        public async Task SendDeletedRequestNotification(string username, string containerName, PTORequestViewModel deletedRequest, PTOEmployee deleter)
        {
            var requestorResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(deletedRequest.EmployeeNumber);
            if (requestorResult.IsFailure) { return; }

            var requestor = requestorResult.Value;
            var message = new Message();
            List<string> recipients = new();

            if (!_environment.IsDevelopment())
            {
                recipients.Add(requestor.Email);

                if (deleter.EmployeeNumber != requestor.EmployeeNumber)
                {
                    recipients.Add(deleter.Email);
                }
            }
            else { recipients.Add(requestor.Email); }

            var delegatesResult = await _employeeService.GetDelegatesAsync();
            var delegates = delegatesResult?.IsSuccess == true
                ? delegatesResult.Value.Where(x => x.EmployeeNumber == requestor.EmployeeNumber)
                : [];

            if (!_environment.IsDevelopment())
            {
                foreach (PTODelegate dg in delegates)
                {
                    var employeeResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(dg.SupervisorNumber);
                    if (employeeResult.IsFailure) { continue; }
                    recipients.Add(employeeResult.Value.Email);
                }

                if (deleter.EmployeeNumber != requestor.SupervisorNumber)
                {
                    var supervisorResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(requestor.SupervisorNumber);
                    if (supervisorResult.IsSuccess)
                    {
                        recipients.Add(supervisorResult.Value.Email);
                    }
                }
            }

            var timeZoneId = await _graphServiceClientWrapper.ResolveCurrentUserTimeZoneIdByUsernameAsync(username);

            message.Body = new ItemBody
            {
                ContentType = BodyType.Html,
                Content = $$"""
                          <b>Request Id:</b> {{deletedRequest.Id}}<br />
                          <b>Requested By:</b> {{WebUtility.HtmlEncode(deletedRequest.NameToString())}}<br />
                          <b>Request Date:</b> {{deletedRequest.RequestDate.ToLocalDateTime(timeZoneId).ToString()}}<br />

                          <b>PTO Start:</b> {{deletedRequest.StartDate.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>PTO End:</b> {{deletedRequest.EndDate.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>Total PTO Hours:</b> {{deletedRequest.TotalHours}}<br />
                          <b>Request Notes:</b> {{WebUtility.HtmlEncode(deletedRequest.EmployeeNotes)}}<br /><br />

                          <b>Deleted Date:</b> {{deletedRequest.DeletedDate!.Value.ToLocalDateTime(timeZoneId).ToString()}}<br />
                          <b>Deleted By:</b> {{WebUtility.HtmlEncode(deleter.NameToString())}}<br /><br />

                          This is an automated message sent by the Atwell PTO system.<br />
                          PTO details can be viewed at https://portal.atwell.com/pto
                          """
            };

            if (deletedRequest.IsApproved)
            {
                message.Subject = $"Approved PTO request for {requestor.NameToString()} was deleted";
            }
            else
            {
                message.Subject = $"PTO request for {requestor.NameToString()} was deleted";
            }

            var attachmentsResult = await _requestsService.GetAttachmentsByRequestIdAsync(deletedRequest.Id);
            var attachments = attachmentsResult.IsSuccess ? attachmentsResult.Value.ToList() : [];
            var messageWithAttachments = await _fileService.AttachFilesToEmailAsync(containerName, message, attachments);
            try
            {
                await _emailService.SendEmailAsync(username, messageWithAttachments, recipients);
            }
            catch (Exception ex)
            {
                await _loggingService.Log(new ClientLogViewModel
                {
                    Level = "Error",
                    Message = "Failed to send PTO deleted request notification email.",
                    Data = ex.Message,
                    Username = username,
                    Source = nameof(EmailService)
                });
            }
        }

    }
}
