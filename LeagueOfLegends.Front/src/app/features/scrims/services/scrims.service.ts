import { Injectable } from "@angular/core";
import { ScrimCreateRequestDto } from "@features/scrims/dto/scrim-create-request.dto";
import { ScrimTargetDto } from "@features/scrims/dto/scrim-target.dto";
import { ScrimSummary } from "@features/scrims/models/scrim-summary.model";
import { ScrimTarget } from "@features/scrims/models/scrim-target.model";
import { Scrim } from "@features/scrims/models/scrim.model";
import { BaseService } from "@shared/services/base.service";
import { Observable } from "rxjs";

@Injectable()
export class ScrimsService extends BaseService {
    public constructor() {
        super("/leagueoflegends/Scrims");
    }

    /** Coming scrims whose host still looks for an opponent. */
    public search(): Observable<ScrimSummary[]> {
        return this.postList(ScrimSummary, "actions/Search", {});
    }

    /** What the teams of the current player will play, propose or have asked for. */
    public listMine(): Observable<ScrimSummary[]> {
        return this.postList(ScrimSummary, "actions/ListMine", {});
    }

    public getByPublicId(publicId: string): Observable<Scrim> {
        return this.getOne(Scrim, publicId);
    }

    public create(request: ScrimCreateRequestDto): Observable<Scrim> {
        return this.post(Scrim, "actions/Create", request);
    }

    /** The host gives up its scrim. */
    public cancel(request: ScrimTargetDto): Observable<ScrimTarget> {
        return this.post(ScrimTarget, "actions/Cancel", request);
    }

    /** The opponent gives up a confirmed match. */
    public withdraw(request: ScrimTargetDto): Observable<Scrim> {
        return this.post(Scrim, "actions/Withdraw", request);
    }
}
