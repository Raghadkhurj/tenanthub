using System.ComponentModel.DataAnnotations;
using TenantHub.Models;

namespace TenantHub.Dtos
{
    public class ProjectQuery
    {
        public string? Search{get;set;}
        public ProjectStatus? Status{get;set;}
        [Range(1,int.MaxValue)]
        public int Page{get;set;}=1;
         [Range(1,50)]
        public int PageSize{get;set;}=10;
        public string SortBy{get;set;}="createdDate";
        public string SortDir{get;set;}="desc";

    }
}