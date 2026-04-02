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
            var recipients = await BuildBaseRecipientsAsync(requestor, supervisor.Email);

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
            var recipients = await BuildBaseRecipientsAsync(requestor);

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
            var recipients = await BuildBaseRecipientsAsync(requestor);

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
            var recipients = await BuildBaseRecipientsAsync(requestor);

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

        private async Task<List<string>> BuildBaseRecipientsAsync(PTOEmployee requestor, string? supervisorEmail = null)
        {
            var recipients = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                requestor.Email
            };

            if (_environment.IsDevelopment())
            {
                return recipients.ToList();
            }

            if (!string.IsNullOrWhiteSpace(supervisorEmail))
            {
                recipients.Add(supervisorEmail);
            }
            else
            {
                var supervisorResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(requestor.SupervisorNumber);
                if (supervisorResult.IsSuccess && !string.IsNullOrWhiteSpace(supervisorResult.Value.Email))
                {
                    recipients.Add(supervisorResult.Value.Email);
                }
            }

            var requestorEmployeeNumber = requestor.EmployeeNumber.Trim();
            var candidateSupervisorNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var delegatesResult = await _employeeService.GetDelegatesAsync();
            if (delegatesResult.IsSuccess)
            {
                foreach (var delegateSupervisorNumber in delegatesResult.Value
                    .Where(x =>
                        x.IsNotified &&
                        string.Equals(x.EmployeeNumber.Trim(), requestorEmployeeNumber, StringComparison.OrdinalIgnoreCase))
                    .Select(x => x.SupervisorNumber?.Trim()))
                {
                    if (!string.IsNullOrWhiteSpace(delegateSupervisorNumber))
                    {
                        candidateSupervisorNumbers.Add(delegateSupervisorNumber);
                    }
                }
            }

            var associationSupervisorsResult = await _employeeService.GetAssociationSupervisorNumbersAsync(requestorEmployeeNumber);
            if (associationSupervisorsResult.IsSuccess)
            {
                foreach (var supervisorNumber in associationSupervisorsResult.Value)
                {
                    if (!string.IsNullOrWhiteSpace(supervisorNumber))
                    {
                        candidateSupervisorNumbers.Add(supervisorNumber.Trim());
                    }
                }
            }

            foreach (var delegatedSupervisorNumber in candidateSupervisorNumbers) // combined Delegates + Associations
            {
                if (string.Equals(delegatedSupervisorNumber, requestorEmployeeNumber, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var supervisionResult = await _employeeService.GetDirectlySupervisedEmployeesAsync(delegatedSupervisorNumber);
                if (supervisionResult.IsFailure || !supervisionResult.Value.Any(x =>
                        string.Equals(x.EmployeeNumber.Trim(), requestorEmployeeNumber, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                var employeeResult = await _employeeService.GetEmployeeByIdOrUsernameAsync(delegatedSupervisorNumber);
                if (employeeResult.IsSuccess && !string.IsNullOrWhiteSpace(employeeResult.Value.Email))
                {
                    recipients.Add(employeeResult.Value.Email);
                }
            }

            return recipients.ToList();
        }
    }
}
