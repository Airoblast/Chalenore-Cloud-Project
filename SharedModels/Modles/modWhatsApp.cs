using System.ComponentModel.DataAnnotations;
using System.Drawing;
using System.Collections.Generic;
using System;

namespace SharedModels.Models
{
    public class EmailRequest
    {
        public string Email { get; set; }
        public string Type { get; set; }
    }
    public class WhatsAppMessages
    {
        public List<WhatsAppMessage> WhatsAppMessage { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }
    public class ApplictionPreview
    {
        public string ApplicationID { get; set; }
    }

    public class WhatsAppMessage
    {
        public string WhatsAppID { get; set; }
        public string Message { get; set; }
        public string MessageShort { get; set; }
        public string CellNumber { get; set; }
        public string? Conversation { get; set; }
        public string DateSend { get; set; }
        public string? DateDelivred { get; set; }
        public string? DateRead { get; set; }
        public string INOut { get; set; }
        public string SendBy { get; set; }
        public string Status { get; set; }
    }

    public class SMSMessage
    {
        public string KeyID { get; set; }
        public string Message { get; set; }
        public string MessageShort { get; set; }
        public string CellNumber { get; set; }
        public string DateSend { get; set; }
        public string? DateDelivred { get; set; }
        public string Status { get; set; }
        public string In_Out { get; set; }
    }
    public class SMSMessages
    {


        public List<SMSMessage> SMSMessage { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }
    public class Conversations
    {
        public List<Conversation> Conversation { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class Conversation
    {
        public string ConversationID { get; set; }
        public string CellNumber { get; set; }
        public int UnRead { get; set; }
        public string Status { get; set; }
        public string? ClosedBy { get; set; }
        public string ClosedDate { get; set; }
        public string? Avatar { get; set; }
        public string? Pic { get; set; }
        public string? InOut { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerAccountID { get; set; }
        public string? Team { get; set; }
        public string? Active {  get; set; }
        
    }

    public class ConversationUsers
    {
        public List<ConversationUser> ConversationUser { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }
    public class ConversationUser
    {
        public string Name { get; set; }



    }

    public class FailedStatementsMod
    {
        public List<Faluere> Faluere { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

   

    public class Faluere
    {
        public string FalureID { get; set; }
        public string AccountID { get; set; }
        public string FDateTime { get; set; }

    }
    public class ConversationMsges
    {
        public string ConversationID { get; set; }
        public string WhatsAppID { get; set; }
        public string Name { get; set; }
        public string Message { get; set; }
        public string CellNumber { get; set; }
        public string DateSend { get; set; }
        public string InOut { get; set; }
        public string Status { get; set; }
        public string Avatar {  get; set; }
        public string Pic { get; set; }
        public string MsgType { get; set; }
        public string icon { get; set; }
        public string Url { get; set; }
        public string Id { get; set; }
        public string Quoted { get; set; }


    }
    public class TransferConversationTeam
    {
        public string ConversationID { get; set; }
        public string NewTeamID { get; set; }
        public string User { get; set; }
    }

    public class ApplictionRating
    {
        public string ApplicationID { get; set; }
        public int Rating { get; set; } = 0;
        public string? Comment { get; set; }
    }
    public class Teams
    {
        public List<Team> Team { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class Team
    {
        public string TeamID { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Email2 { get; set; }
        public string SalesCode { get; set; }

    }
    public class TeamEmails
    {
        public string Email { get; set; }

    }
    public class TeamUsers
    {
        public string TeamID { get; set; }
        public string Name { get; set; }
        public string Manager { get; set; }

    }

    public class ChatBotOption
    {
        public string BotID { get; set; }
        public string MenuOption { get; set; }
        public string TeamLink { get; set; }
    }

    public class Clients
    {
        public List<Client> Client { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class Profile
    {
        public string Name { get; set; }
        public string Password { get; set; }
        public string Email { get; set; }
        public string CellNo { get; set; }
    }
    public class Client
    {
        public string Acc { get; set; }
        public string Name { get; set; }
        public string? Postal_Address { get; set; }
        public string? Arrears { get; set; }
        public string? FirstInst { get; set; }
        public string? LastInst { get; set; }
        public string? Dealer { get; set; }
        public string? Goods { get; set; }
        public string? Bank_Type { get; set; }
        public string? Bank_Branch { get; set; }
        public string? Bank_Acc_No { get; set; }
        public string? DODate { get; set; }
        public string? Inst { get; set; }
        public string? Acc_Total { get; set; }
        public string? Now_Due { get; set; }
        public string? CrCtrlr { get; set; }
        public string? Full_First_Name { get; set; }
        public string? Surname { get; set; }
        public string ID_No { get; set; }
        public string? Emp_No { get; set; }
        public string? Work_Address { get; set; }
        public string? Street_Address { get; set; }
        public string? Cell { get; set; }
        public string? Tel_Home { get; set; }
        public string? Tel_Work { get; set; }
        public string? Tel_Fax { get; set; }
        public string Employer { get; set; }
        public string? Bureaux_Score { get; set; }
        public string? Date_Of_Score { get; set; }
        public string? Auth_No { get; set; }
        public string? GoodBad { get; set; }
        public string SAccCode { get; set; }
        public string? BDay { get; set; }
        public string? Email { get; set; }
        public string? EasyPay { get; set; }
        public string? DealerCode { get; set; }

    }

    public class ChatBotTemps
    {
        public List<ChatBotTemp> ChatBotTemp { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class ChatBotTemp
    {
        public string id { get; set; }
        public string Name { get; set; }
        public string? Template { get; set; }


    }
    public class MyTemps
    {
        public List<MyTemp> MyTemp { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }
    public class MyTemp
    {
        public string id { get; set; }

        [StringLength(15, ErrorMessage = "Name length can't be more than 15.")]
        public string Name { get; set; }
        public string? Template { get; set; }
        public string? UserName { get; set; }
        public string? Category { get; set; }


    }
    public class mod_Categorys
    {
        public string CategoryName { get; set; }
    }
    public class MailingLists
    {
        public List<MailingList> MailingList { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class NotificationSubscription
    {
        public string? AccountID { get; set; }

        public string? Url { get; set; }

        public string? P256dh { get; set; }

        public string? Auth { get; set; }
    }
    public class MailingList
    {
        public string Name { get; set; }
        public string? Subject { get; set; }
        public string? EMailMsg { get; set; }
        public string? WhatsAppMsg { get; set; }
        public string? WordDoc { get; set; }
        public string? FromAddress { get; set; }
        public string? PDFName { get; set; }
        public string? MetaTemplate { get; set; }
        public string? MetaParameters { get; set; }
        public string? SMSTemplate { get; set; }
        public string? SMSParameters { get; set; }
        public string? FromUserName { get; set; }
        public string? FromPassword { get; set; }

    }
    public class Emplyers
    {
        public List<Emplyer> Emplyer { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class Emplyer
    {
        public string ContractNo { get; set; }
        public string? Employer { get; set; }
        public string? Address { get; set; }
        public string? Address1 { get; set; }
        public string? Address2 { get; set; }
        public string? Address3 { get; set; }
        public string? Tel_No_Used { get; set; }
        public string? Email_Address { get; set; }
        public string? Spoke_To { get; set; }
        public string? Designation { get; set; }
        public string? Suppervisor_Name { get; set; }



    }


    public class Dealers
    {
        public List<W_Dealer> Dealer { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class W_Dealer
    {
        public string Line { get; set; }
        public string SalesRep { get; set; }
        public string? DealerName { get; set; }
        public string? DealerCode { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? PostalCode { get; set; }
        public string? Cell { get; set; }
        public string? Owner { get; set; }
        public string? Contact { get; set; }
        public string? ContactNo { get; set; }

    }

    public class WebDealers
    {
        public List<WebDealer> WebDealer { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class WebDealer
    {
        public string Code { get; set; }
        public string StoreName { get; set; }
        public string TelNo { get; set; }
        public string Email { get; set; }
        public string Owner { get; set; }
        public string? Entry_ID { get; set; }

    }

    public class DealersWithCodes
    {
        public List<DealerWithCode> Dealer { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class DealerWithCode
    {
        public string ID { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string CellNo { get; set; }
        public string Dealer_Code { get; set; }
    }

    public class Notification
    {
        public string UserID { get; set; }
        public string ConversationID { get; set; }
        public string? UnreadMSGES { get; set; }


    }

    public class Signature
    {
        public string ApplicationID { get; set; }
        public string SignatureType { get; set; }
        public string SignatureBase64 { get; set; }

    }

    public class mod_Users
    {
        public List<mod_User> User { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class mod_User
    {
        public string AccountID { get; set; }
        public string Email { get; set; }
        public string? Password { get; set; }
        public string Name { get; set; }
        public string? LastName { get; set; }
        public string? Avatar { get; set; }
        public string? Role { get; set; }
        public string? UserCode { get; set; }
        public string? Title { get; set; }
        public string? Visable { get; set; }
        public string? MailboxUsername { get; set; }
        public string? MailBoxPassword { get; set; }
        public string? ChallenorSystemUsername { get; set; }
        public string? PBXUserToUsername { get; set; }
        public string? DeviceID { get; set; }
        public string? UserGroup { get; set; }
        public string? WhatsAppLink { get; set; }
        public string? approverType { get; set; }
        public string? CrCtrlr { get; set; }
    }

    public class Applications
    {
        public List<Application> _Application { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class mod_ApplicationFiles
    {
        public string ApplicationID { get; set; }
        public string DocumentType { get; set; }
        public string URL { get; set; }
        public long? TotalTokensUsed { get; set; }
        public long? StatsTokensUsed { get; set; }
    }
    public class Application
    {
        public string ApplicationID { get; set; }
        public string Name { get; set; }
        public string Surname { get; set; }
        public string? DebtReview { get; set; }
        public string? PrevAddress1 { get; set; }
        public string? PrevAddress2 { get; set; }
        public string? EmployerName { get; set; }
        public string? EmployerAddress1 { get; set; }
        public string? EmployerAddress2 { get; set; }
        public string? EmployerClockNo { get; set; }
        public string? EmployerOcupation { get; set; }
        public string? EmployerNetSalery { get; set; }
        public string? EmployerHowLong { get; set; }
        public string? EmployerDepartment { get; set; }
        public string? EmployerPayDate { get; set; }
        public string? EmployerNameOfSupervisor { get; set; }
        public string? EmployerHREmail { get; set; }
        public string? OtherIncome { get; set; }
        public string? SEmployerName { get; set; }
        public string? SEmployerAddress1 { get; set; }
        public string? SEmployerAddress2 { get; set; }
        public string? SEmployerClockNo { get; set; }
        public string? SEmployerOcupation { get; set; }
        public string? SEmployerNetSalery { get; set; }
        public string? SEmployerHowLong { get; set; }
        public string? SEmployerDepartment { get; set; }
        public string? SEmployerPayDate { get; set; }
        public string? SEmployerNameOfSupervisor { get; set; }
        public string? SEmployerHREmail { get; set; }
        public string? RelitiveName1 { get; set; }
        public string? RelitiveRelationShip1 { get; set; }
        public string? RelitiveAddress11 { get; set; }
        public string? RelitiveAddress12 { get; set; }
        public string? RelitiveEmployer1 { get; set; }
        public string? RelitiveHome1 { get; set; }
        public string? RelitiveWork1 { get; set; }
        public string? RelitiveName2 { get; set; }
        public string? RelitiveRelationShip2 { get; set; }
        public string? RelitiveAddress21 { get; set; }
        public string? RelitiveAddress22 { get; set; }
        public string? RelitiveEmployer2 { get; set; }
        public string? RelitiveHome2 { get; set; }
        public string? RelitiveWork2 { get; set; }
        public string? Description1 { get; set; }
        public string? Description2 { get; set; }
        public string? Description3 { get; set; }
        public string? Total1 { get; set; }
        public string? Total2 { get; set; }
        public string? Total3 { get; set; }
        public string? BankName { get; set; }
        public string? Branch { get; set; }
        public string? AccountNo { get; set; }
        public string? AccountType { get; set; }
        public string? MethodeOfPayment { get; set; }
        public string? DebitOrderDate { get; set; }
        public DateTime? CustomerSig { get; set; }
        public string? SpouseSig { get; set; }
        public string? ConsultentSig { get; set; }
        public bool? DebitOrderAgree { get; set; } = false;
        public bool? TandCAgree { get; set; } = false;
        public bool? PreAgreement { get; set; } = false;
        public string? Marketing { get; set; }
        public string? SalesPerson { get; set; }
        public string? Popi { get; set; }

    }

    

    public class Fileuploads
    {
        public List<Fileupload> Fileupload { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }
    public class Fileupload
    {
        public string ApplicationID { get; set; }
        public string DocumentType { get; set; }
        public string URL { get; set; }
    }

    public class mod_Groups
    {
        public List<mod_Group> Group { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class mod_Group
    {
        public string Chat_ID { get; set; }
        public string Name { get; set; }
        public string MessageShort { get; set; }
        public string LastMsgFrom { get; set; }
        public int UnRead { get; set; }
        public string? Avatar { get; set; }
        public string? DateReceipt { get; set; }
        public string? Category { get; set; }
        public string? Delete { get; set; }
        public bool IsChecked { get; set; }
    }

    public class Mod_GroupIcon
    {
        public string media { get; set; }
    }

    public class mod_UpdateGroup
    {
        public string Chat_ID { get; set; }
        public string? Name { get; set; }
        public string? MessageShort { get; set; }
        public string? LastMsgFrom { get; set; }
        public string? Avatar { get; set; }
        public string? DateReceipt { get; set; }
        public string? Category { get; set; }
        public string? Delete { get; set; }
    }

    public class GroupMsges
    {
        public string GroupID { get; set; }
        public string WhatsAppID { get; set; }
        public string Name { get; set; }
        public string Message { get; set; }
        public string Captune { get; set; }
        public string CellNumber { get; set; }
        public string From_Name { get; set; }
        public string DateSend { get; set; }
        public string InOut { get; set; }
        public string Status { get; set; }
        public string Avatar { get; set; }
        public string Pic { get; set; }
        public string MsgType { get; set; }
        public string icon { get; set; }
        public string Url { get; set; }
        public string File_Name { get; set; }
        public string Id { get; set; }

    }

    public class mod_GroupsParticipants
    {
        public List<mod_GroupsParticipant> Group { get; set; } = new();
        public int TotalCount { get; set; } = 0; // The total count of items before paging
        public float page { get; set; }
        public float perPage { get; set; }
        public float totalPages { get; set; }
    }

    public class mod_GroupsParticipant
    {
        public string GroupID { get; set; }
        public string ID { get; set; }
        public string Rank { get; set; }
        public string Name { get; set; }
        public string About { get; set; }
        public string Avatar { get; set; }
    }
}

