using System;
using System.Collections.Generic;
using Shoootz.Models.Error;
using Shoootz.Models.Udp;

namespace Shoootz.Services.Data;

internal interface IDataProcessor
{
    event EventHandler<UdpRawModel>? RawDataLogged;

    IReadOnlyList<UdpRawModel> RawLogEntries { get; }

    int GetCount(ShotCategoryType category);

    void Start();
}
